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

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
