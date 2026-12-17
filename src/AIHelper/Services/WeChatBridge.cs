using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AIHelper.Common;

namespace AIHelper.Services;

/// <summary>
/// 微信收集桥接：进程调用 wx4_bridge.py（保留原 Python 逆向内核，避免 C# 直连风险）。
/// 输出为纯 ASCII JSON，本类负责解析为强类型对象。
/// </summary>
public static class WeChatBridge
{
    /// <summary>检查登录结果。</summary>
    public class LoginResult
    {
        public bool ok { get; set; }
        public bool logged_in { get; set; }
        public List<string> wxids { get; set; } = new();
        public string? account_dir { get; set; }
        public string? db_storage { get; set; }
        public string? xwechat_root { get; set; }
        public string? weixin_exe { get; set; }
        public string? error { get; set; }
    }

    /// <summary>群聊项。</summary>
    public class GroupItem
    {
        public string username { get; set; } = "";
        public string display { get; set; } = "";
    }

    /// <summary>群聊列表结果。</summary>
    public class GroupsResult
    {
        public bool ok { get; set; }
        public int count { get; set; }
        public List<GroupItem> groups { get; set; } = new();
        public string? error { get; set; }
    }

    /// <summary>导出结果。</summary>
    public class ExportResult
    {
        public bool ok { get; set; }
        public int count { get; set; }
        public string? display { get; set; }
        public string? txt { get; set; }
        public string? csv { get; set; }
        public string? zip { get; set; }
        public string? error { get; set; }
    }

    /// <summary>通用布尔结果（key/decrypt）。</summary>
    public class BoolResult
    {
        public bool ok { get; set; }
        public string? error { get; set; }
    }

    /// <summary>探测可用的 Python 解释器；找不到返回 null。</summary>
    public static string? FindPython()
    {
        // 1) 优先内置 Python（发布包自包含）
        if (File.Exists(AppPaths.EmbeddedPythonExe)) return AppPaths.EmbeddedPythonExe;

        // 2) 开发期 WorkBuddy 自带环境
        if (File.Exists(AppPaths.PythonExe)) return AppPaths.PythonExe;

        // 3) 常见固定路径
        var cands = new List<string>
        {
            @"C:\Python313\python.exe",
            @"C:\Python312\python.exe",
            @"C:\Python311\python.exe",
            @"C:\Users\Administrator\AppData\Local\Programs\Python\Python313\python.exe",
            @"C:\Users\Administrator\AppData\Local\Programs\Python\Python312\python.exe",
        };
        foreach (var c in cands)
            if (File.Exists(c)) return c;

        // 4) 命令探测
        foreach (var cmd in new[] { "python", "py" })
        {
            var p = TryWhich(cmd);
            if (p != null) return p;
        }
        return null;
    }

    private static string? TryWhich(string cmd)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "where",
                Arguments = cmd,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p == null) return null;
            var out1 = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            if (p.ExitCode == 0)
            {
                var line = out1.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (line != null && File.Exists(line.Trim())) return line.Trim();
            }
        }
        catch { }
        return null;
    }

    /// <summary>运行桥接脚本并返回原始 stdout；失败抛异常。</summary>
    private static string Run(string[] args)
    {
        var py = FindPython();
        if (py == null) throw new Exception("未找到 Python 运行环境");

        var bridge = AppPaths.Wx4Bridge;
        if (!File.Exists(bridge)) throw new Exception("找不到 wx4_bridge.py");

        var psi = new ProcessStartInfo
        {
            FileName = py,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        psi.ArgumentList.Add(bridge);
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new Exception("无法启动 Python 进程");
        var stdout = p.StandardOutput.ReadToEnd();
        p.WaitForExit();

        var json = stdout.Trim();
        if (json == "")
            throw new Exception("桥接脚本无输出");
        return json;
    }

    private static T? Parse<T>(string json) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(json); }
        catch { return null; }
    }

    /// <summary>检测微信登录状态。</summary>
    public static LoginResult? CheckLogin()
    {
        try { return Parse<LoginResult>(Run(new[] { "check_login" })); }
        catch { return null; }
    }

    /// <summary>提取密钥。</summary>
    public static BoolResult? ExtractKey()
    {
        try { return Parse<BoolResult>(Run(new[] { "key", "--key-file", AppPaths.Wx4Keys })); }
        catch { return null; }
    }

    /// <summary>解密全部数据库。</summary>
    public static BoolResult? Decrypt()
    {
        try { return Parse<BoolResult>(Run(new[] { "decrypt", "--key-file", AppPaths.Wx4Keys, "--out-dir", AppPaths.Wx4Decrypted })); }
        catch { return null; }
    }

    /// <summary>一键：提取密钥 + 解密，并校验产物。</summary>
    public static bool KeyAndDecrypt()
    {
        var rk = ExtractKey();
        if (rk == null || !rk.ok) return false;

        var rd = Decrypt();
        if (rd == null || !rd.ok) return false;

        return File.Exists(Path.Combine(AppPaths.Wx4Decrypted, "session", "session.db"));
    }

    /// <summary>加载群聊列表。</summary>
    public static GroupsResult? ListGroups()
    {
        try { return Parse<GroupsResult>(Run(new[] { "list_groups", "--decrypted-dir", AppPaths.Wx4Decrypted })); }
        catch { return null; }
    }

    /// <summary>导出指定群聊指定日期的数据。</summary>
    public static ExportResult? ExportGroup(string session, string dateStr)
    {
        try
        {
            return Parse<ExportResult>(Run(new[]
            {
                "export_group",
                "--decrypted-dir", AppPaths.Wx4Decrypted,
                "--session", session,
                "--date", dateStr,
                "--out", AppPaths.Wx4Export
            }));
        }
        catch { return null; }
    }
}
