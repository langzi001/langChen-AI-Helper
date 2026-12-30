namespace AIHelper;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // 离线渲染测试：--render <输出png路径>
        if (args.Length >= 2 && args[0] == "--render")
        {
            RenderTest.Run(args[1]);
            return;
        }

        // 工作钟卡片离线预览：--clock-card <输出目录>
        if (args.Length >= 2 && args[0] == "--clock-card")
        {
            Pages.ClockCardRenderTest.Run(args[1]);
            return;
        }

        // 主界面 UI 预览：--ui-preview <输出目录>
        if (args.Length >= 2 && args[0] == "--ui-preview")
        {
            ApplicationConfiguration.Initialize();
            UiPreview.Run(args[1]);
            return;
        }

        // 离线预览：--preview 打开猫+键盘独立预览窗
        if (args.Length >= 1 && args[0] == "--preview")
        {
            ApplicationConfiguration.Initialize();
            Pet.CatKeyboardForm.Run();
            return;
        }

        // 常驻托盘：启动后只显示托盘图标，主页面等由右键菜单按需打开
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayAppContext());
    }
}
