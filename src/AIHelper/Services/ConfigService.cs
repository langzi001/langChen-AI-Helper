using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;
using AIHelper.Common;

namespace AIHelper.Services;

/// <summary>AI 配置项。</summary>
public class AiConfigItem
{
    public string name { get; set; } = "";
    public string baseUrl { get; set; } = "";
    public string key { get; set; } = "";        // 加密后的 key
    public string model { get; set; } = "";      // 模型名（可为空，为空时自动探测）
    public string imageModel { get; set; } = ""; // 生图模型名（如 Kwai-Kolors/Kolors、cogview-4；可空，生图页自动记忆）
    public bool isDefault { get; set; }
}

/// <summary>AI 配置根。</summary>
public class AiConfigRoot
{
    public List<AiConfigItem> configs { get; set; } = new();
}

/// <summary>工作钟配置。</summary>
public class ClockConfig
{
    public List<string> workDays { get; set; } = new();
    public string workStart { get; set; } = "09:00";
    public string workEnd { get; set; } = "18:00";
    /// <summary>午休开始；空或与结束相同表示不计午休。</summary>
    public string lunchStart { get; set; } = "12:00";
    /// <summary>午休结束。</summary>
    public string lunchEnd { get; set; } = "13:00";
    public string fontColor { get; set; } = "#FFFFFF";
    public string bgColor { get; set; } = "#1E293B";
    public int payday { get; set; } = 10;
    public double dailyIncome { get; set; } = 500;
    /// <summary>悬浮球位置记忆（左上角坐标；int.MinValue = 未设置，用默认初始点）。</summary>
    public int ballX { get; set; } = int.MinValue;
    public int ballY { get; set; } = int.MinValue;
}

/// <summary>桌宠配置。</summary>
public class PetConfig
{
    public string type { get; set; } = "黑猫";
    public string scene { get; set; } = "normal";
    /// <summary>宠物大小（30/60/100，表示当前大小的百分比；缺省 100）。</summary>
    public int size { get; set; } = 100;
    /// <summary>桌宠位置记忆（左上角坐标；int.MinValue = 未设置，用默认初始点）。</summary>
    public int posX { get; set; } = int.MinValue;
    public int posY { get; set; } = int.MinValue;
}

/// <summary>
/// 配置读写 + AES 加密（与原 PowerShell 版精确对齐，保证旧数据可读）。
/// 密钥派生：MachineGuid + "|" + "AiHelper-AI-Key-v1" → SHA256 → 32 字节 key。
/// </summary>
public static class ConfigService
{
    private const string Salt = "AiHelper-AI-Key-v1";

    /// <summary>派生 AES 密钥（256-bit）。</summary>
    public static byte[] GetCryptoKey()
    {
        string guid;
        try
        {
            guid = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", null) as string;
        }
        catch { guid = null; }

        if (string.IsNullOrWhiteSpace(guid))
            guid = Environment.MachineName;

        var raw = guid + "|" + Salt;
        using var sha = SHA256.Create();
        return sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
    }

    /// <summary>AES-256-CBC 加密，返回 "base64(iv):base64(cipher)"；失败返回 null。</summary>
    public static string? Encrypt(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return null;
        try
        {
            using var aes = Aes.Create();
            aes.Key = GetCryptoKey();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.GenerateIV();
            var iv = aes.IV;
            using var enc = aes.CreateEncryptor();
            var plainBytes = Encoding.UTF8.GetBytes(plain);
            var cipher = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
            return Convert.ToBase64String(iv) + ":" + Convert.ToBase64String(cipher);
        }
        catch { return null; }
    }

    /// <summary>解密 "base64(iv):base64(cipher)"；失败返回 null。</summary>
    public static string? Decrypt(string stored)
    {
        if (string.IsNullOrEmpty(stored)) return null;
        try
        {
            var parts = stored.Split(':');
            if (parts.Length != 2) return null;
            var iv = Convert.FromBase64String(parts[0]);
            var cipher = Convert.FromBase64String(parts[1]);
            using var aes = Aes.Create();
            aes.Key = GetCryptoKey();
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var dec = aes.CreateDecryptor();
            var plainBytes = dec.TransformFinalBlock(cipher, 0, cipher.Length);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch { return null; }
    }

    // ---- AI 配置 ----
    public static AiConfigRoot LoadAiConfig()
    {
        if (!File.Exists(AppPaths.AiConfigFile)) return new AiConfigRoot();
        try
        {
            var raw = File.ReadAllText(AppPaths.AiConfigFile, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(raw)) return new AiConfigRoot();
            return JsonSerializer.Deserialize<AiConfigRoot>(raw) ?? new AiConfigRoot();
        }
        catch { return new AiConfigRoot(); }
    }

    public static bool SaveAiConfig(AiConfigRoot root)
    {
        try
        {
            var json = JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = false });
            File.WriteAllText(AppPaths.AiConfigFile, json, new UTF8Encoding(false));
            return true;
        }
        catch { return false; }
    }

    /// <summary>取默认 AI（解密后的 key + 模型名）；无默认返回 null。</summary>
    public static (string name, string baseUrl, string key, string model)? GetDefaultAi()
    {
        var root = LoadAiConfig();
        var def = root.configs.FirstOrDefault(c => c.isDefault);
        if (def == null) return null;
        return (def.name, def.baseUrl, Decrypt(def.key) ?? "", def.model ?? "");
    }

    // ---- 工作钟配置 ----
    public static ClockConfig? LoadClockConfig()
    {
        if (!File.Exists(AppPaths.ClockConfigFile)) return null;
        try
        {
            var raw = File.ReadAllText(AppPaths.ClockConfigFile, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(raw)) return null;
            return JsonSerializer.Deserialize<ClockConfig>(raw);
        }
        catch { return null; }
    }

    public static bool SaveClockConfig(ClockConfig cfg)
    {
        try
        {
            var json = JsonSerializer.Serialize(cfg);
            File.WriteAllText(AppPaths.ClockConfigFile, json, new UTF8Encoding(false));
            return true;
        }
        catch { return false; }
    }

    // ---- 桌宠配置 ----
    public static PetConfig? LoadPetConfig()
    {
        if (!File.Exists(AppPaths.PetConfigFile)) return null;
        try
        {
            var raw = File.ReadAllText(AppPaths.PetConfigFile, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(raw)) return null;
            return JsonSerializer.Deserialize<PetConfig>(raw);
        }
        catch { return null; }
    }

    public static bool SavePetConfig(PetConfig cfg)
    {
        try
        {
            var json = JsonSerializer.Serialize(cfg);
            File.WriteAllText(AppPaths.PetConfigFile, json, new UTF8Encoding(false));
            return true;
        }
        catch { return false; }
    }
}
