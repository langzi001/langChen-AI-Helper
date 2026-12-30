using System.Drawing;
using System.Drawing.Imaging;

namespace AIHelper;

/// <summary>把主界面各页渲成 PNG，便于核对视觉，不影响运行逻辑。</summary>
static class UiPreview
{
    public static void Run(string outDir)
    {
        Directory.CreateDirectory(outDir);
        using var f = new MainForm();
        f.StartPosition = FormStartPosition.Manual;
        f.Location = new Point(-32000, -32000);
        f.Show();
        Application.DoEvents();

        Capture(f, Path.Combine(outDir, "_ui_home.png"));

        f.ShowPanel("tool");
        Application.DoEvents();
        Capture(f, Path.Combine(outDir, "_ui_tool.png"));

        f.ShowPanel("life");
        Application.DoEvents();
        Capture(f, Path.Combine(outDir, "_ui_life.png"));

        f.ShowPanel("ai");
        Application.DoEvents();
        Capture(f, Path.Combine(outDir, "_ui_ai.png"));

        f.ShowToolList();
        Application.DoEvents();
        f.ShowPanel("collect");
        Application.DoEvents();
        Capture(f, Path.Combine(outDir, "_ui_collect.png"));

        f.ShowPanel("image");
        Application.DoEvents();
        Capture(f, Path.Combine(outDir, "_ui_image.png"));

        var clock = new Pages.ClockPage(f);
        using var dlg = new Form
        {
            Text = "工作钟配置",
            Size = new Size(470, 620),
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-32000, -32000),
        };
        Common.Ui.StyleDialog(dlg);
        var panel = clock.ConfigPanel;
        panel.Parent?.Controls.Remove(panel);
        dlg.Controls.Add(panel);
        dlg.Show();
        Application.DoEvents();
        Capture(dlg, Path.Combine(outDir, "_ui_clock.png"));
        dlg.Close();

        f.Close();
    }

    private static void Capture(Form f, string path)
    {
        using var bmp = new Bitmap(f.ClientSize.Width, f.ClientSize.Height);
        f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.ClientSize));
        bmp.Save(path, ImageFormat.Png);
    }
}
