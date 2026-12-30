using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace AIHelper.Services;

/// <summary>
/// DeepSeek 直连服务（对齐 ds_analyze.py 的 call_deepseek）。
/// 支持：多模型自动探测（/v1/models）、候选模型逐个尝试、thinking 参数自动降级。
/// </summary>
public static class DeepSeekService
{
    private const string DefaultBaseUrl = "https://api.deepseek.com";
    private const string DefaultModel = "deepseek-chat";

    // 与原 ds_analyze.py 的 SYSTEM_PROMPT 完全一致
    private const string SystemPrompt =
        "你是一名资深的微信群聊数据分析师，擅长把聊天记录整理成一份信息密度高、可直接阅读的「群聊日报」。" +
        "请用简体中文，严格基于给定的聊天记录，输出一份结构化日报。" +
        "必须严格使用以下 Markdown 结构，标题层级（# 与 ## 与 ###）和标记（-、Q/A 等）必须原样保留：\n" +
        "\n" +
        "# 第一行固定为群名 + 「日报」（例如：电脑装机交流群日报）\n" +
        "第二行写时间范围（用聊天记录里最早和最晚的时间，格式 YYYY-MM-DD HH:mm 至 YYYY-MM-DD HH:mm）\n" +
        "第三行写一句整体概述（群内主要讨论了什么、整体氛围、信息价值，一句话，80 字以内）\n" +
        "\n" +
        "## 数据概览\n" +
        "用 - 分点列出：消息总数、参与发言人数、持续时长（天/小时）、主要话题数量。\n" +
        "\n" +
        "## 讨论热点\n" +
        "提炼 3-7 个主要话题，每个话题用 ### 作为小标题，格式如下：\n" +
        "### 话题名称（热度：高热/中热/低热）\n" +
        "第一行写时间范围（YYYY-MM-DD HH:mm 至 HH:mm）\n" +
        "第二行写话题详细内容（谁说了什么、关键信息、数据、结论，尽量具体，2-4 句）\n" +
        "最后一行写关键词（用空格分隔，3-5 个）\n" +
        "\n" +
        "## 重要消息汇总\n" +
        "挑出 3-5 条最重要的单条消息，每条格式：\n" +
        "- 发送者 时间\n" +
        "  消息内容\n" +
        "  为什么重要（一句话点评）\n" +
        "\n" +
        "## 有趣对话或金句\n" +
        "若有幽默、梗、有趣的对话就提炼 1-3 条（没有则写『暂无』），每条带发送者和内容。\n" +
        "\n" +
        "## 问题与解答\n" +
        "若聊天记录里有提问和回答，用 Q/A 格式列出（Q：问题 A：答案——回答者）；没有则写『暂无』。\n" +
        "\n" +
        "## 活跃榜 TOP5\n" +
        "按发言条数从高到低列出前 5 位：\n" +
        "1. 发送者 123 条\n" +
        "2. ...\n" +
        "\n" +
        "## 活跃时间线\n" +
        "列出最活跃的几个时段（按小时区间，如 14:00-14:59（191 条）、15:00-15:59（186 条））。\n" +
        "\n" +
        "## 关键词\n" +
        "最后一行列出全文核心关键词（10-20 个，用空格分隔）。\n" +
        "\n" +
        "要求：\n" +
        "1. 严格基于聊天记录，不编造不存在的消息、数字、人名。\n" +
        "2. 消息数、参与人数、活跃榜、时间线等数字尽量从记录里统计或合理估算，并标注「约」。\n" +
        "3. 人名用聊天记录里的真实昵称。\n" +
        "4. 内容要具体、有信息量，不要空洞的套话。\n" +
        "5. 整体控制在 1500 字以内。";

    /// <summary>分析结果：成功返回 Text，失败返回 Error 描述。</summary>
    public sealed record AnalyzeResult(string? Text, string? Error);

    /// <summary>把 base_url 规整成 /v1/chat/completions 完整端点。</summary>
    public static string BuildEndpoint(string baseUrl)
    {
        var url = baseUrl.TrimEnd('/');
        if (url.EndsWith("/chat/completions")) return url;
        // /v1：OpenAI 兼容中转；/v4：智谱 BigModel（不再误套 /v1 导致 404）
        if (url.EndsWith("/v1") || url.EndsWith("/v4")) return url + "/chat/completions";
        return url + "/v1/chat/completions";
    }

    /// <summary>把 base_url 规整成 /v1/models 端点。</summary>
    public static string BuildModelsEndpoint(string baseUrl)
    {
        var url = baseUrl.TrimEnd('/');
        if (url.EndsWith("/v1") || url.EndsWith("/v4")) return url + "/models";
        return url + "/v1/models";
    }

    /// <summary>查询该 API 支持的模型 id 列表；失败返回空列表。</summary>
    public static async Task<List<string>> ListModelsAsync(string apiKey, string baseUrl)
    {
        var list = new List<string>();
        baseUrl = string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl;
        var url = BuildModelsEndpoint(baseUrl);
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
            using var resp = await http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            var body = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in data.EnumerateArray())
                {
                    if (item.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
                    {
                        var mid = id.GetString();
                        if (!string.IsNullOrWhiteSpace(mid) && !list.Contains(mid)) list.Add(mid);
                    }
                }
            }
        }
        catch { /* 探测失败忽略，由调用方兜底 */ }
        return list;
    }

    /// <summary>
    /// 调用 DeepSeek 生成群聊日报分析文本。
    /// model 为空或为默认占位时，会自动探测该 API 可用模型；否则优先用指定模型，失败再回退探测结果。
    /// </summary>
    public static async Task<AnalyzeResult> AnalyzeAsync(string apiKey, string content, string baseUrl, string? model = null)
    {
        baseUrl = string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl;
        var endpoint = BuildEndpoint(baseUrl);

        // 自动探测该 API 支持的模型（中转 API 常限制模型名）
        var detected = await ListModelsAsync(apiKey, baseUrl);

        // 组装候选模型顺序
        var candidates = new List<string>();
        var explicitModel = string.IsNullOrWhiteSpace(model) ||
                            string.Equals(model!.Trim(), DefaultModel, StringComparison.OrdinalIgnoreCase)
                            ? null : model!.Trim();
        if (explicitModel != null) candidates.Add(explicitModel);
        foreach (var m in detected) if (!candidates.Contains(m)) candidates.Add(m);
        if (!candidates.Contains(DefaultModel)) candidates.Add(DefaultModel);

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };

        string? lastError = null;
        foreach (var m in candidates)
        {
            var payload = BuildPayload(m, content);

            // 每个模型先带 thinking 尝试，再降级去 thinking 尝试
            foreach (var useThinking in new[] { true, false })
            {
                if (!useThinking) payload.Remove("thinking");

                var (status, body) = await PostRawAsync(http, endpoint, apiKey, payload);
                if (status >= 200 && status < 300)
                {
                    var text = TryParseContent(body);
                    if (text != null) return new AnalyzeResult(text, null);
                    lastError = "模型返回内容为空（可能被截断或模型不支持）";
                    continue;
                }

                lastError = ExtractError(body);
            }
        }

        return new AnalyzeResult(null, lastError ?? "AI 接口无响应");
    }

    private static Dictionary<string, object> BuildPayload(string model, string content) => new()
    {
        ["model"] = model,
        ["messages"] = new object[]
        {
            new { role = "system", content = SystemPrompt },
            new { role = "user", content = content },
        },
        ["temperature"] = 0.3,
        ["max_tokens"] = 8192,
        ["stream"] = false,
        ["thinking"] = new { type = "disabled" }
    };

    private static async Task<(int Status, string Body)> PostRawAsync(HttpClient http, string endpoint, string apiKey, Dictionary<string, object> payload)
    {
        var json = JsonSerializer.Serialize(payload);
        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
        req.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var resp = await http.SendAsync(req);
        var body = await resp.Content.ReadAsStringAsync();
        return ((int)resp.StatusCode, body);
    }

    /// <summary>从响应 body 解析 content；失败或为空返回 null。</summary>
    private static string? TryParseContent(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var choices = doc.RootElement.GetProperty("choices");
            if (choices.GetArrayLength() == 0) return null;
            var msg = choices[0].GetProperty("message");
            if (msg.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String)
            {
                var t = c.GetString();
                return string.IsNullOrWhiteSpace(t) ? null : t.Trim();
            }
            return null;
        }
        catch { return null; }
    }

    /// <summary>从错误响应 body 提取可读错误信息。</summary>
    private static string ExtractError(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "接口返回空响应";
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("error", out var err))
            {
                if (err.ValueKind == JsonValueKind.Object && err.TryGetProperty("message", out var m))
                    return m.GetString() ?? body;
                if (err.ValueKind == JsonValueKind.String) return err.GetString() ?? body;
            }
            if (root.TryGetProperty("message", out var msg)) return msg.GetString() ?? body;
        }
        catch { /* 非 JSON，原样返回截断 */ }
        return body.Length > 300 ? body[..300] : body;
    }
}
