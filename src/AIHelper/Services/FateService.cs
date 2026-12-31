using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AIHelper.Services;

/// <summary>
/// 命理：聊天接口生成人生 K 线 JSON。只读复用 DeepSeekService 端点/探测，不改其源码，不引用 ImageService。
/// </summary>
public static class FateService
{
    public sealed record FateResult(FateReport? Report, string? Error);

    public static async Task<FateResult> GenerateAsync(
        string apiKey, string baseUrl, string? chatModel, FateInput input)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return new FateResult(null, "未设置 Key");
        if (input == null || string.IsNullOrWhiteSpace(input.yearPillar))
            return new FateResult(null, "请先填写四柱八字");

        var endpoint = DeepSeekService.BuildEndpoint(baseUrl);
        var system = FatePrompt.System;
        var user = FatePrompt.BuildUser(input);
        var candidates = await BuildCandidates(apiKey, baseUrl, chatModel);
        if (candidates.Count == 0)
            return new FateResult(null, "没有可用的聊天模型，请检查 AI 配置");

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
        string? lastError = null;
        foreach (var m in candidates)
        {
            var payload = new Dictionary<string, object>
            {
                ["model"] = m,
                ["messages"] = new object[]
                {
                    new { role = "system", content = system },
                    new { role = "user", content = user },
                },
                ["temperature"] = 0.7,
                ["max_tokens"] = 16384,
                ["stream"] = false,
            };

            var (status, body) = await PostRawAsync(http, endpoint, apiKey, payload);
            if (status >= 200 && status < 300)
            {
                var report = ParseReport(body);
                if (report != null) return new FateResult(report, null);
                lastError = "模型返回格式不正确";
                continue;
            }
            lastError = ExtractError(body);
        }
        return new FateResult(null, lastError ?? "AI 接口无响应");
    }

    private static async Task<List<string>> BuildCandidates(string apiKey, string baseUrl, string? chatModel)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(chatModel) && !IsImageModel(chatModel))
            candidates.Add(chatModel.Trim());
        if (baseUrl.Contains("bigmodel", StringComparison.OrdinalIgnoreCase))
        {
            const string fallback = "glm-4-flash";
            if (!candidates.Contains(fallback)) candidates.Add(fallback);
        }
        if (candidates.Count == 0)
        {
            foreach (var m in await DeepSeekService.ListModelsAsync(apiKey, baseUrl))
            {
                if (IsImageModel(m)) continue;
                candidates.Add(m);
                if (candidates.Count >= 3) break;
            }
        }
        return candidates;
    }

    private static bool IsImageModel(string? model)
    {
        if (string.IsNullOrWhiteSpace(model)) return false;
        var m = model.ToLowerInvariant();
        return m.Contains("cogview") || m.Contains("kolors") || m.Contains("flux")
            || m.Contains("dall-e") || m.Contains("gpt-image") || m.Contains("stable-diffusion")
            || m.Contains("imagen");
    }

    internal static FateReport? ParseReport(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var msg = doc.RootElement.GetProperty("choices")[0].GetProperty("message");
            var content = msg.GetProperty("content").GetString();
            if (string.IsNullOrWhiteSpace(content)) return null;

            var json = content.Trim();
            var block = Regex.Match(json, "```(?:json)?\\s*([\\s\\S]*?)```", RegexOptions.IgnoreCase);
            if (block.Success) json = block.Groups[1].Value.Trim();
            else
            {
                int a = json.IndexOf('{'), b = json.LastIndexOf('}');
                if (a >= 0 && b > a) json = json[a..(b + 1)];
            }

            var r = JsonSerializer.Deserialize<FateReport>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = JsonNumberHandling.AllowReadingFromString,
            });
            if (r == null || r.chartPoints == null || r.chartPoints.Count == 0) return null;
            r.summary ??= "";
            r.personality ??= "";
            r.career ??= "";
            r.wealth ??= "";
            r.relationship ??= "";
            r.health ??= "";
            r.family ??= "";
            return r;
        }
        catch { return null; }
    }

    private static async Task<(int Status, string Body)> PostRawAsync(
        HttpClient http, string endpoint, string apiKey, Dictionary<string, object> payload)
    {
        var json = JsonSerializer.Serialize(payload);
        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
        req.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var resp = await http.SendAsync(req);
        var body = await resp.Content.ReadAsStringAsync();
        return ((int)resp.StatusCode, body);
    }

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
        catch { }
        return body.Length > 300 ? body[..300] : body;
    }
}

public sealed class FateInput
{
    public string gender { get; set; } = "男";
    public string birthYear { get; set; } = "";
    public string yearPillar { get; set; } = "";
    public string monthPillar { get; set; } = "";
    public string dayPillar { get; set; } = "";
    public string hourPillar { get; set; } = "";
    public string startAge { get; set; } = "";
    public string firstDaYun { get; set; } = "";
}

public sealed class FateKLinePoint
{
    public int age { get; set; }
    public int year { get; set; }
    public string ganZhi { get; set; } = "";
    public string? daYun { get; set; }
    public double open { get; set; }
    public double close { get; set; }
    public double high { get; set; }
    public double low { get; set; }
    public double score { get; set; }
    public string reason { get; set; } = "";
}

public sealed class FateReport
{
    public string[] bazi { get; set; } = Array.Empty<string>();
    public string summary { get; set; } = "";
    public int summaryScore { get; set; }
    public string personality { get; set; } = "";
    public int personalityScore { get; set; }
    public string career { get; set; } = "";
    public int careerScore { get; set; }
    public string wealth { get; set; } = "";
    public int wealthScore { get; set; }
    public string relationship { get; set; } = "";
    public int relationshipScore { get; set; }
    public string health { get; set; } = "";
    public int healthScore { get; set; }
    public string family { get; set; } = "";
    public int familyScore { get; set; }
    public List<FateKLinePoint> chartPoints { get; set; } = new();
}

internal static class FatePrompt
{
    public const string System =
        "你是一位资深的八字命理分析师，擅长用通俗、克制、正向的语言解读命理，并会结合人生阶段做趋势解读。\n" +
        "请严格只输出 JSON，不要输出任何解释、前后缀或 markdown 代码块标记。\n" +
        "\n" +
        "一、输入约定：四柱已由用户排好，你无需重新排盘；大运由用户给出第一步与起运年龄，你按规则延续。\n" +
        "\n" +
        "二、年龄采用虚岁，从 1 岁到 100 岁，共 100 个流年点。\n" +
        "\n" +
        "三、大运排法：以用户给出的第一步大运为起点，每步管 10 年。\n" +
        "- 顺行：按六十甲子顺序前进（如 甲子→乙丑→丙寅…）\n" +
        "- 逆行：按六十甲子顺序后退（如 甲子→癸亥→壬戌…）\n" +
        "- 起运年龄之前，daYun 填「童限」。\n" +
        "\n" +
        "四、评分：各维度 0–10 分；评分要有明显起伏（体现运势高低），禁止输出平滑直线。\n" +
        "\n" +
        "五、输出 JSON 结构（字段名严格照此）：\n" +
        "{\n" +
        "  \"bazi\": [\"年柱\",\"月柱\",\"日柱\",\"时柱\"],\n" +
        "  \"summary\": \"命理总评（约 100 字）\",\n" +
        "  \"summaryScore\": 8,\n" +
        "  \"personality\": \"性格分析（约 80 字）\",\n" +
        "  \"personalityScore\": 8,\n" +
        "  \"career\": \"事业分析（约 80 字）\",\n" +
        "  \"careerScore\": 7,\n" +
        "  \"wealth\": \"财富分析（约 80 字）\",\n" +
        "  \"wealthScore\": 7,\n" +
        "  \"relationship\": \"情感婚姻分析（约 80 字）\",\n" +
        "  \"relationshipScore\": 6,\n" +
        "  \"health\": \"健康分析（约 60 字）\",\n" +
        "  \"healthScore\": 6,\n" +
        "  \"family\": \"六亲分析（约 60 字）\",\n" +
        "  \"familyScore\": 7,\n" +
        "  \"chartPoints\": [\n" +
        "    {\"age\":1,\"year\":1990,\"ganZhi\":\"庚午\",\"daYun\":\"童限\",\"open\":50,\"close\":55,\"high\":60,\"low\":45,\"score\":55,\"reason\":\"约 20 字流年批断\"}\n" +
        "  ]\n" +
        "}\n" +
        "\n" +
        "六、chartPoints 规则：\n" +
        "- age：虚岁；year：公历年；ganZhi：该年流年干支（每年一变）；daYun：当前大运（10 年一变）。\n" +
        "- open/close/high/low：该年运势开/收/高/低，取值 0–100，满足 low ≤ open,close ≤ high。\n" +
        "- score：该年综合评分 0–100。\n" +
        "- reason：20–30 字流年批断，简洁描述吉凶趋势，不要空话套话。\n" +
        "\n" +
        "七、价值观：表述积极、理性、克制；不制造恐慌；避免宿命论式的绝对断言；涉及健康时仅做趋势性提醒并建议理性就医。";

    public static string BuildUser(FateInput input)
    {
        bool shun = IsShunXing(input.gender, input.yearPillar);
        string dir = shun ? "顺行" : "逆行";
        string why = shun
            ? (input.gender == "女" ? "女阴年顺行" : "男阳年顺行")
            : (input.gender == "女" ? "女阳年逆行" : "男阴年逆行");
        return
            "四柱已由用户排好，请勿重新排盘。\n" +
            $"性别：{input.gender}\n" +
            $"出生年：{input.birthYear}（阳历）\n" +
            $"年柱：{input.yearPillar}\n" +
            $"月柱：{input.monthPillar}\n" +
            $"日柱：{input.dayPillar}\n" +
            $"时柱：{input.hourPillar}\n" +
            $"起运年龄：{input.startAge}（虚岁）\n" +
            $"第一步大运：{input.firstDaYun}\n" +
            $"大运方向：{dir}（{why}）\n" +
            "请按系统约定输出 1–100 岁流年 JSON。";
    }

    private static bool IsShunXing(string gender, string yearPillar)
    {
        char stem = '\0';
        foreach (var c in yearPillar ?? "")
        {
            if ("甲乙丙丁戊己庚辛壬癸".IndexOf(c) >= 0) { stem = c; break; }
        }
        bool yang = "甲丙戊庚壬".IndexOf(stem) >= 0;
        bool male = (gender ?? "").Trim() != "女";
        return male ? yang : !yang;
    }
}
