using System.Drawing;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace AIHelper.Services;

/// <summary>
/// 生图服务（OpenAI 兼容 /images/generations）。支持硅基流动 Kolors、智谱 CogView 等。
/// 另提供「模板转换」：走聊天接口把用户文案整理成可直接喂给生图模型的提示词。
/// 全部异步，绝不阻塞 UI 线程。
/// </summary>
public static class ImageService
{
    /// <summary>生图结果：成功返回 Image，失败返回 Error。</summary>
    public sealed record ImageResult(Bitmap? Image, string? Error);

    /// <summary>模板转换结果：成功返回整理后的提示词，失败返回 Error。</summary>
    public sealed record RefineResult(string? Prompt, string? Error);

    // 模板转换系统提示词：把随意文案整理成生图提示词
    private const string RefineSystemPrompt =
        "你是一名专业的 AI 绘画提示词工程师。用户会给你一段随意的中文文案，" +
        "请把它整理成一段可以直接喂给文生图模型（如 Kolors、CogView）的高质量中文提示词。要求：\n" +
        "1. 忠实保留用户文案的核心意图、主体与情感，不得改变主题；\n" +
        "2. 补充画面细节：主体外观与动作、场景环境、构图视角、光影氛围、色彩与艺术风格，" +
        "并加上画质词（如：高清、细节丰富、专业摄影）；\n" +
        "3. 只输出一段连贯的中文提示词正文，100~200 字，不分点、不加标题、不加引号、不输出任何解释或前后缀；\n" +
        "4. 不要出现真实人名、品牌名与敏感内容，必要时做泛化处理。";

    // 图生图（带参考图）模板转换系统提示词：整理成对原图的编辑指令
    private const string RefineEditSystemPrompt =
        "你是一名专业的 AI 图像编辑提示词工程师。用户提供了一张参考图，并给出想对原图做的调整，" +
        "请把用户文案整理成一段可以直接喂给图生图模型（如 Kolors）的中文编辑提示词。要求：\n" +
        "1. 明确描述在参考图基础上保留什么（主体、构图、整体风格）、修改什么（用户指定的变化），不得偏离用户的修改意图；\n" +
        "2. 补充修改后的画面细节：光影、色彩、质感，并加上画质词（如：高清、细节丰富）；\n" +
        "3. 只输出一段连贯的中文提示词正文，80~180 字，不分点、不加标题、不加引号、不输出任何解释或前后缀；\n" +
        "4. 不要出现真实人名、品牌名与敏感内容，必要时做泛化处理。";

    /// <summary>规整 baseUrl：补协议头、去掉误贴的聊天端点后缀。</summary>
    private static string NormalizeBaseUrl(string baseUrl)
    {
        var url = baseUrl.Trim().TrimEnd('/');
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            url = "https://" + url;
        if (url.EndsWith("/chat/completions"))
            url = url[..^"/chat/completions".Length];
        return url;
    }

    /// <summary>
    /// 把 baseUrl 规整成 /images/generations 完整端点。
    /// 裸域名自动补 /v1（与 DeepSeekService.BuildEndpoint 行为对齐）；
    /// 已带 /v1（硅基流动/OpenAI 中转）或 /v4（智谱）的直接拼。
    /// </summary>
    public static string BuildImageEndpoint(string baseUrl)
    {
        var url = NormalizeBaseUrl(baseUrl);
        if (url.EndsWith("/images/generations")) return url;
        if (url.EndsWith("/v1") || url.EndsWith("/v4")) return url + "/images/generations";
        return url + "/v1/images/generations";
    }

    /// <summary>
    /// 生成图片。model 必填（硅基流动不传会 404）。
    /// 字段自动适配：硅基流动用 image_size，智谱/OpenAI 用 size/n。
    /// referenceImage 可选（JPEG 字节）：传入则走图生图——硅基流动等用 images 数组（2026-12-18 起替代旧 image 参数）；
    /// 智谱生图接口不支持参考图，直接返回友好错误。
    /// 响应优先 b64_json，否则 url 立即下载（国内供应商 url 为临时链接）。
    /// </summary>
    public static async Task<ImageResult> GenerateAsync(
        string apiKey, string baseUrl, string model,
        string prompt, string size = "1024x1024", string? negativePrompt = null,
        byte[]? referenceImage = null)
    {
        if (string.IsNullOrWhiteSpace(model))
            return new ImageResult(null, "请先填写生图模型 ID（如 Kwai-Kolors/Kolors）");
        if (string.IsNullOrWhiteSpace(prompt))
            return new ImageResult(null, "提示词为空，请先输入文案或点「模板转换」");

        bool silicon = baseUrl.Contains("siliconflow", StringComparison.OrdinalIgnoreCase);
        bool bigmodel = baseUrl.Contains("bigmodel", StringComparison.OrdinalIgnoreCase);
        bool hasRef = referenceImage != null && referenceImage.Length > 0;
        if (hasRef && bigmodel)
            return new ImageResult(null, "智谱生图接口不支持参考图（cogview 系列为纯文生图）。图生图请切换到硅基流动配置（Kwai-Kolors/Kolors，免费），或移除参考图后再生图");
        var endpoint = BuildImageEndpoint(baseUrl);
        var payload = new Dictionary<string, object>
        {
            ["model"] = model.Trim(),
            ["prompt"] = prompt,
            [silicon ? "image_size" : "size"] = size,
        };
        if (!silicon) payload["n"] = 1;   // 硅基流动 2026-09-30 起下线 batch_size，不再传数量字段
        if (hasRef)
        {
            // 官方新参数：images 对象数组，url 属性接受图片 URL 或 base64 编码字符串（Kolors 最多 1 张）
            payload["images"] = new object[] { new { url = Convert.ToBase64String(referenceImage!) } };
        }
        if (bigmodel)
            payload["watermark_enabled"] = false;   // 智谱官方无水印（需先在控制台「安全管理→去水印管理」签免责声明，未签会被静默忽略）
        if (!string.IsNullOrWhiteSpace(negativePrompt))
            payload["negative_prompt"] = negativePrompt;

        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
            var (status, body) = await PostRawAsync(http, endpoint, apiKey, payload, siliconNoWatermark: silicon);
            if (status < 200 || status >= 300)
                return new ImageResult(null, $"HTTP {status}：{ExtractError(body)}");

            // 有些网关/中转对不存在的路径返回 200 + HTML 网页，先识别，避免 JSON 解析异常
            if (LooksLikeHtml(body))
                return new ImageResult(null, "该 API 返回了网页而非 JSON：此地址可能不支持生图接口。请确认 API 支持 /v1/images/generations，或改用硅基流动（https://api.siliconflow.cn/v1）配置");

            using var doc = JsonDocument.Parse(body);
            // 标准 OpenAI 格式返回 data 数组；硅基流动部分响应（尤其图生图）返回顶层 images 数组，两者都兼容
            JsonElement items = default;
            bool hasItems = false;
            if (doc.RootElement.TryGetProperty("data", out var data) &&
                data.ValueKind == JsonValueKind.Array && data.GetArrayLength() > 0)
            { items = data; hasItems = true; }
            else if (doc.RootElement.TryGetProperty("images", out var imgs) &&
                imgs.ValueKind == JsonValueKind.Array && imgs.GetArrayLength() > 0)
            { items = imgs; hasItems = true; }
            if (!hasItems)
                return new ImageResult(null, "接口未返回图片数据：" + Snippet(body));

            var item = items[0];
            if (item.TryGetProperty("b64_json", out var b64) && b64.ValueKind == JsonValueKind.String)
            {
                var bytes = Convert.FromBase64String(b64.GetString()!);
                return new ImageResult(BytesToBitmap(bytes), null);
            }
            if (item.TryGetProperty("url", out var urlEl) && urlEl.ValueKind == JsonValueKind.String)
            {
                var url = urlEl.GetString()!;
                // 兼容 data URI 形式
                var marker = "base64,";
                int idx = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && idx >= 0)
                    return new ImageResult(BytesToBitmap(Convert.FromBase64String(url[(idx + marker.Length)..])), null);

                var bytes = await http.GetByteArrayAsync(url);   // 临时链接，立即下载转存
                return new ImageResult(BytesToBitmap(bytes), null);
            }
            return new ImageResult(null, "响应中无 url 或 b64_json");
        }
        catch (TaskCanceledException)
        {
            return new ImageResult(null, "生成超时，请重试");
        }
        catch (JsonException)
        {
            return new ImageResult(null, "该 API 返回的不是 JSON：此地址可能不支持生图接口，请确认 API 支持 /v1/images/generations，或改用硅基流动配置");
        }
        catch (Exception ex)
        {
            return new ImageResult(null, "生成出错：" + ex.Message);
        }
    }

    /// <summary>
    /// 模板转换：把用户文案整理成生图提示词（走聊天接口 /chat/completions）。
    /// chatModel 为空时自动探测该 API 可用模型（取前 3 个候选逐个尝试）。
    /// hasReferenceImage=true 时改用「对原图做调整」的编辑指令整理。
    /// </summary>
    public static async Task<RefineResult> RefinePromptAsync(
        string apiKey, string baseUrl, string? chatModel, string rawText, bool hasReferenceImage = false)
    {
        if (string.IsNullOrWhiteSpace(rawText))
            return new RefineResult(null, "文案为空");

        var normalized = NormalizeBaseUrl(baseUrl);
        var endpoint = DeepSeekService.BuildEndpoint(normalized);   // 复用现有端点规整

        var candidates = new List<string>();
        // 配置里的聊天模型若是生图模型（如 cogview-3-flash），不能用于聊天整理，跳过
        if (!string.IsNullOrWhiteSpace(chatModel) && !LooksLikeImageModel(chatModel))
        {
            candidates.Add(chatModel.Trim());
        }
        // 聊天模型缺失/为生图模型时，回退供应商免费聊天模型；也作为指定模型失败后的兜底
        var def = DefaultChatModelFor(normalized);
        if (def != null && !candidates.Contains(def)) candidates.Add(def);
        if (candidates.Count == 0)
        {
            var detected = await DeepSeekService.ListModelsAsync(apiKey, normalized);
            foreach (var m in detected)
            {
                if (LooksLikeImageModel(m)) continue;
                candidates.Add(m);
                if (candidates.Count >= 3) break;
            }
        }
        if (candidates.Count == 0)
            return new RefineResult(null, "未指定聊天模型，且未能探测到可用模型（可在 AI 配置里填写模型名）");

        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
            string? lastError = null;
            foreach (var m in candidates)
            {
                var payload = new Dictionary<string, object>
                {
                    ["model"] = m,
                    ["messages"] = new object[]
                    {
                        new { role = "system", content = hasReferenceImage ? RefineEditSystemPrompt : RefineSystemPrompt },
                        new { role = "user", content = rawText },
                    },
                    ["temperature"] = 0.7,
                    ["max_tokens"] = 1024,
                    ["stream"] = false,
                };

                var (status, body) = await PostRawAsync(http, endpoint, apiKey, payload);
                if (status >= 200 && status < 300)
                {
                    var text = TryParseContent(body);
                    if (text != null) return new RefineResult(text, null);
                    lastError = "模型返回内容为空";
                    continue;
                }
                lastError = ExtractError(body);
            }
            return new RefineResult(null, lastError ?? "AI 接口无响应");
        }
        catch (TaskCanceledException)
        {
            return new RefineResult(null, "整理超时，请重试");
        }
        catch (Exception ex)
        {
            return new RefineResult(null, "整理出错：" + ex.Message);
        }
    }

    /// <summary>模型 ID 是否为生图模型（生图模型走聊天接口会返回图片而非文本，不能用于模板转换）。</summary>
    public static bool LooksLikeImageModel(string? model)
    {
        if (string.IsNullOrWhiteSpace(model)) return false;
        var m = model.ToLowerInvariant();
        return m.Contains("cogview") || m.Contains("kolors") || m.Contains("flux")
            || m.Contains("dall-e") || m.Contains("gpt-image") || m.Contains("stable-diffusion")
            || m.Contains("imagen");
    }

    /// <summary>供应商默认免费聊天模型（模板转换兜底）。智谱 glm-4-flash 已实测免费可用。</summary>
    private static string? DefaultChatModelFor(string baseUrl)
    {
        if (baseUrl.Contains("bigmodel", StringComparison.OrdinalIgnoreCase)) return "glm-4-flash";
        return null;
    }

    private static async Task<(int Status, string Body)> PostRawAsync(
        HttpClient http, string endpoint, string apiKey, Dictionary<string, object> payload,
        bool siliconNoWatermark = false)
    {
        var json = JsonSerializer.Serialize(payload);
        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
        if (siliconNoWatermark)
            req.Headers.TryAddWithoutValidation("X-Enable-Watermark", "0");   // 硅基流动官方无水印开关
        req.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var resp = await http.SendAsync(req);
        var body = await resp.Content.ReadAsStringAsync();
        return ((int)resp.StatusCode, body);
    }

    /// <summary>字节流转 Bitmap（复制一份，脱离流生命周期）。</summary>
    private static Bitmap BytesToBitmap(byte[] bytes)
    {
        using var ms = new MemoryStream(bytes);
        using var tmp = new Bitmap(ms);
        return new Bitmap(tmp);
    }

    /// <summary>从聊天响应解析 content；失败或为空返回 null。</summary>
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

    /// <summary>从错误响应 body 提取可读错误信息（与 DeepSeekService 同思路）。</summary>
    private static string ExtractError(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "接口返回空响应";
        if (LooksLikeHtml(body)) return "接口返回了网页而非 JSON（地址可能不支持生图接口）";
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
        return Snippet(body);
    }

    /// <summary>响应是否像 HTML 网页（以 &lt; 开头，如 &lt;!DOCTYPE / &lt;html）。</summary>
    private static bool LooksLikeHtml(string body)
    {
        var t = body.TrimStart();
        return t.StartsWith('<');
    }

    /// <summary>截断 body 便于展示（避免超长刷屏）。</summary>
    private static string Snippet(string body)
    {
        var t = body.Trim();
        return t.Length > 200 ? t[..200] + "…" : t;
    }
}