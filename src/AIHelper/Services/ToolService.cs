using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace AIHelper.Services;

/// <summary>
/// 工具板块的业务逻辑（符号替换 / JSON / 标点 / 时间戳 / 去重 / 转义）。
/// 与原 PowerShell 辅助函数逐一对应。
/// </summary>
public static class ToolService
{
    /// <summary>把 \n \t \r \\ 转成真实字符（符号替换用）。</summary>
    public static string UnescapeSymbol(string s)
    {
        if (s == null) return "";
        s = s.Replace("\\\\", "@@BS@@");
        s = s.Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t");
        s = s.Replace("@@BS@@", "\\");
        return s;
    }

    /// <summary>JSON 美化：还原 \uXXXX 并加缩进换行（等价 ConvertTo-PrettyJson）。</summary>
    public static string PrettyJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return "";

        // 还原 \uXXXX
        json = Regex.Replace(json, @"\\u([0-9a-fA-F]{4})", m =>
            ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());

        int indent = 0;
        var sb = new StringBuilder();
        bool inString = false, escaped = false;
        foreach (var c in json)
        {
            if (inString)
            {
                sb.Append(c);
                if (escaped) escaped = false;
                else if (c == '\\') escaped = true;
                else if (c == '"') inString = false;
            }
            else if (c == '"') { sb.Append('"'); inString = true; }
            else if (c == '{') { sb.Append('{'); indent++; sb.Append("\r\n"); sb.Append(new string(' ', indent * 2)); }
            else if (c == '}') { indent--; sb.Append("\r\n"); sb.Append(new string(' ', indent * 2)); sb.Append('}'); }
            else if (c == '[') { sb.Append('['); indent++; sb.Append("\r\n"); sb.Append(new string(' ', indent * 2)); }
            else if (c == ']') { indent--; sb.Append("\r\n"); sb.Append(new string(' ', indent * 2)); sb.Append(']'); }
            else if (c == ',') { sb.Append(','); sb.Append("\r\n"); sb.Append(new string(' ', indent * 2)); }
            else if (c == ':') { sb.Append(": "); }
            else
            {
                if (c != ' ' && c != '\t' && c != '\r' && c != '\n')
                    sb.Append(c);
            }
        }
        return sb.ToString();
    }

    /// <summary>识别并格式化 JSON（返回美化结果；失败返回 null）。</summary>
    public static string? FormatJsonInput(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        var cands = new List<string> { s };

        var m = Regex.Match(s, @"\{[\s\S]*\}|\[[\s\S]*\]");
        if (m.Success) cands.Add(m.Value);

        var u = s.Replace("\\\"", "\"").Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\r", "\r").Replace("\\\\", "\\");
        cands.Add(u);
        var m2 = Regex.Match(u, @"\{[\s\S]*\}|\[[\s\S]*\]");
        if (m2.Success) cands.Add(m2.Value);

        foreach (var c in cands)
        {
            try
            {
                using var doc = JsonDocument.Parse(c);
                var compact = JsonSerializer.Serialize(doc.RootElement);
                return PrettyJson(compact);
            }
            catch { }
        }
        return null;
    }

    /// <summary>标点转换（direction: toCN / toEN）。</summary>
    public static string ConvertPunctuation(string text, string direction)
    {
        if (text == null) return "";
        var sb = new StringBuilder();
        bool dqOpen = true, sqOpen = true;

        var mapCN = new Dictionary<char, char> {
            { ',', '，' }, { '.', '。' }, { '?', '？' }, { '!', '！' }, { ';', '；' },
            { ':', '：' }, { '(', '（' }, { ')', '）' }, { '[', '【' }, { ']', '】' },
            { '<', '《' }, { '>', '》' }
        };
        var mapEN = new Dictionary<char, char> {
            { '，', ',' }, { '。', '.' }, { '？', '?' }, { '！', '!' }, { '；', ';' },
            { '：', ':' }, { '（', '(' }, { '）', ')' }, { '【', '[' }, { '】', ']' },
            { '《', '<' }, { '》', '>' }, { '、', ',' }
        };

        foreach (var ch in text.ToCharArray())
        {
            var s = ch.ToString();
            string outp;
            if (direction == "toCN")
            {
                if (s == "\"") { outp = dqOpen ? "“" : "”"; dqOpen = !dqOpen; }
                else if (s == "'") { outp = sqOpen ? "‘" : "’"; sqOpen = !sqOpen; }
                else if (mapCN.ContainsKey(ch)) outp = mapCN[ch].ToString();
                else outp = s;
            }
            else
            {
                if (s == "“" || s == "”") outp = "\"";
                else if (s == "‘" || s == "’") outp = "'";
                else if (mapEN.ContainsKey(ch)) outp = mapEN[ch].ToString();
                else outp = s;
            }
            sb.Append(outp);
        }
        return sb.ToString();
    }

    /// <summary>时间戳转换。mode: 0 秒→日期 / 1 毫秒→日期 / 2 日期→秒 / 3 日期→毫秒。</summary>
    public static string ConvertTimestamp(string input, int mode)
    {
        var epochUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        switch (mode)
        {
            case 0:
                var ts0 = double.Parse(input);
                return epochUtc.AddSeconds(ts0).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            case 1:
                var ts1 = double.Parse(input);
                return epochUtc.AddMilliseconds(ts1).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff");
            case 2:
                var dt2 = DateTime.Parse(input);
                return ((long)dt2.ToUniversalTime().Subtract(epochUtc).TotalSeconds).ToString();
            case 3:
                var dt3 = DateTime.Parse(input);
                return ((long)dt3.ToUniversalTime().Subtract(epochUtc).TotalMilliseconds).ToString();
            default:
                return "";
        }
    }

    /// <summary>去除转义：按勾选项替换。</summary>
    public static string RemoveEscapes(string s, bool bs, bool quote, bool nl, bool tab, bool cr)
    {
        var placeholder = ((char)1).ToString();
        if (bs) s = s.Replace("\\\\", placeholder);
        if (quote) s = s.Replace("\\\"", "\"");
        if (nl) s = s.Replace("\\n", "\n");
        if (tab) s = s.Replace("\\t", "\t");
        if (cr) s = s.Replace("\\r", "\r");
        s = s.Replace(placeholder, "\\");
        return s;
    }

    /// <summary>按行去重（保持首次出现顺序），返回 (结果, 去重条数)。</summary>
    public static (string result, int dupCount) DedupLines(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return ("", 0);
        var lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        var seen = new HashSet<string>();
        var result = new List<string>();
        int dupCount = 0;
        foreach (var ln in lines)
        {
            var line = ln.Trim();
            if (line == "") continue;
            if (seen.Add(line)) result.Add(line);
            else dupCount++;
        }
        return (string.Join("\r\n", result), dupCount);
    }
}
