namespace AIHelper.Common;

/// <summary>
/// 全局路径管理。配置目录随项目（config\），外部依赖（微信/Moect/Python）保留路径常量。
/// </summary>
public static class AppPaths
{
    /// <summary>程序所在目录（单文件发布时即 exe 所在目录）。</summary>
    public static string BaseDir => AppContext.BaseDirectory;

    /// <summary>配置目录（随项目）。</summary>
    public static string ConfigDir => Path.Combine(BaseDir, "config");

    /// <summary>AI 配置（加密，key 字段 AES 加密）。</summary>
    public static string AiConfigFile => Path.Combine(ConfigDir, "ai_config.dat");

    /// <summary>工作钟配置（明文 JSON）。</summary>
    public static string ClockConfigFile => Path.Combine(ConfigDir, "clock_config.json");

    /// <summary>桌宠配置（明文 JSON）。</summary>
    public static string PetConfigFile => Path.Combine(ConfigDir, "pet_config.json");

    /// <summary>宠物素材目录。</summary>
    public static string PetImgDir => Path.Combine(ConfigDir, "pet_img");

    /// <summary>旧配置目录（用于首次运行自动迁移，只读不写）。</summary>
    public static string LegacyConfigDir => @"D:\zht\AI\AI_helper_config";

    // ---- 微信收集 / 内置 Python（发布后随包自包含） ----

    private static string? _wx4Dir;

    /// <summary>
    /// wx4 内核目录：优先程序目录（发布后 wx4_bridge.py 与 exe 同级），
    /// 否则回退到开发期目录 D:\zht\AI\Moect。
    /// </summary>
    public static string Wx4Dir
    {
        get
        {
            if (_wx4Dir != null) return _wx4Dir;
            var local = Path.Combine(BaseDir, "wx4_bridge.py");
            _wx4Dir = File.Exists(local) ? BaseDir : @"D:\zht\AI\Moect";
            return _wx4Dir;
        }
    }

    /// <summary>wx4 桥接脚本。</summary>
    public static string Wx4Bridge => Path.Combine(Wx4Dir, "wx4_bridge.py");

    /// <summary>AI 分析脚本（保留备用）。</summary>
    public static string DsAnalyze => Path.Combine(Wx4Dir, "ds_analyze.py");

    /// <summary>微信主程序路径。</summary>
    public static string WechatPath => @"D:\soft\WeChat\Weixin\Weixin.exe";

    /// <summary>内置 Python 目录（发布包随带的绿色 Python，程序目录下 python\）。</summary>
    public static string EmbeddedPythonDir => Path.Combine(BaseDir, "python");

    /// <summary>内置 Python 解释器。</summary>
    public static string EmbeddedPythonExe => Path.Combine(EmbeddedPythonDir, "python.exe");

    /// <summary>Python 解释器（开发期回退用，WorkBuddy 自带环境）。</summary>
    public static string PythonExe => @"C:\Users\Administrator\.workbuddy\binaries\python\versions\3.13.12\python.exe";

    /// <summary>桌面路径。</summary>
    public static string DesktopPath => Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

    /// <summary>AI 分析报告输出目录（桌面）。</summary>
    public static string ReportOutDir => Path.Combine(DesktopPath, "AI分析报告");

    /// <summary>微信密钥文件（wx4_keys.json）。</summary>
    public static string Wx4Keys => Path.Combine(Wx4Dir, "wx4_keys.json");

    /// <summary>微信解密后的数据库目录。</summary>
    public static string Wx4Decrypted => Path.Combine(Wx4Dir, "decrypted");

    /// <summary>微信聊天记录导出目录。</summary>
    public static string Wx4Export => Path.Combine(Wx4Dir, "export");

    /// <summary>确保配置目录与宠物素材目录存在。</summary>
    public static void EnsureDirs()
    {
        Directory.CreateDirectory(ConfigDir);
        Directory.CreateDirectory(PetImgDir);
    }

    /// <summary>
    /// 首次运行迁移：若新 config 目录缺少某文件，而旧目录存在，则拷贝过来（不删除旧文件）。
    /// </summary>
    public static void MigrateLegacyConfigOnce()
    {
        try
        {
            if (!Directory.Exists(LegacyConfigDir)) return;

            MigrateFile("ai_config.dat", AiConfigFile);
            MigrateFile("clock_config.json", ClockConfigFile);
            MigrateFile("pet_config.json", PetConfigFile);

            // 宠物素材目录
            var legacyPetImg = Path.Combine(LegacyConfigDir, "pet_img");
            if (Directory.Exists(legacyPetImg))
            {
                foreach (var f in Directory.GetFiles(legacyPetImg, "*.png"))
                {
                    var dest = Path.Combine(PetImgDir, Path.GetFileName(f));
                    if (!File.Exists(dest))
                        File.Copy(f, dest, overwrite: false);
                }
            }
        }
        catch { /* 迁移失败不影响启动 */ }
    }

    private static void MigrateFile(string name, string destPath)
    {
        if (File.Exists(destPath)) return;
        var src = Path.Combine(LegacyConfigDir, name);
        if (File.Exists(src))
            File.Copy(src, destPath, overwrite: false);
    }
}
