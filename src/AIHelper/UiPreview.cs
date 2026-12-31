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

        {
            var fate = new Pages.FatePage(f);
            using var fateDlg = new Form
            {
                Text = "命理",
                Size = new Size(540, 750),
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
                BackColor = Common.Theme.Bg,
            };
            Common.Ui.StyleDialog(fateDlg);
            fateDlg.Size = new Size(540, 750);
            fateDlg.Location = new Point(-32000, -32000);
            fate.Panel.Visible = true;
            fate.Panel.Dock = DockStyle.Fill;
            fate.Panel.AutoScroll = false;
            fateDlg.Controls.Add(fate.Panel);
            fateDlg.Show();
            Application.DoEvents();
            Capture(fateDlg, Path.Combine(outDir, "_ui_fate.png"));

            var pts = new List<Services.FateKLinePoint>();
            var rng = new Random(2);
            double c = 52;
            for (int i = 1; i <= 100; i++)
            {
                double o = c;
                c = Math.Clamp(c + rng.NextDouble() * 14 - 6.5, 12, 92);
                pts.Add(new Services.FateKLinePoint
                {
                    age = i, open = o, close = c,
                    high = Math.Max(o, c) + rng.NextDouble() * 8,
                    low = Math.Min(o, c) - rng.NextDouble() * 8
                });
            }
            using var k = Pages.FateKLineRenderer.Render(pts, 1040, 168);
            k.Save(Path.Combine(outDir, "_ui_fate_kline.png"), ImageFormat.Png);
            var dummy = new Services.FateReport
            {
                summary = "乾造丁火生寅月，印旺身强，庚财戊伤透出，才思与执行力兼具。青年多磨练，中年财官渐旺，宜稳中求进，靠专业与口碑积累。人生K线先抑后扬，三十四岁后迎来上升段。",
                summaryScore = 8,
                personality = "敦厚笃实，重信守诺，但内心极度固执，甚至有些执拗。外表沉默稳重，内心求胜欲强烈，好胜心极强，不甘落人后。潜意识里有极强的投机心理和赌性，容易在圈子中充当「带头大哥」的角色，但也容易因为盲目义气而破财。做决定时往往凭直觉，缺少精细计算，宜多用心智少用情绪。",
                personalityScore = 7,
                career = "身旺比劫旺，不宜从事控部就班的行政工作。最适合自由职业、合伙生意、金融投机、土木工程或房地产。因喜金水，涉足流动性强、冷链物流、五金器械等行业亦大有可为。天赋在抗压能力和资源整合，适合在动荡的市场中博取高收益。",
                careerScore = 7,
                wealth = "命带群比争财，财运起伏极大。年轻时财来财去，容易因为朋友、担保或盲目投资而亏损。三十四岁后大运后，遇关有力，财库大开，不仅能守住钱，更能通过资本运作实现财富指数级增长。属于「前半生金散尽，后半生富走通人」的类型。",
                wealthScore = 9,
                relationship = "男命以财星为妻，年干癸水偏财被克，且妻宫未土为比劫，婚姻宫坐忌神。暗示情路坎坷，容易陷入三角关系或配偶个性强势。早婚不利，极易离异；晚婚（三十岁后）可解。伴侣多为能干但脾气大的类型，需多包容。",
                relationshipScore = 6,
                health = "火土偏旺，注意肝胆、肠胃与作息。熬夜伤身，宜早睡少酒。运动以舒展为主，避免过度透支。中年以后尤需关注血压与睡眠质量。",
                healthScore = 6,
                family = "六亲有情，兄弟助力明显，但亦有争夺。父母宫尚可，宜孝顺积德。子女缘中年后更稳，教养宜刚柔并济，少用高压。",
                familyScore = 7,
                bazi = new[] { "庚午", "戊寅", "丁丑", "甲辰" },
                chartPoints = pts
            };
            using var poster = Pages.FatePosterRenderer.Render(dummy, k);
            poster.Save(Path.Combine(outDir, "_ui_fate_poster.png"), ImageFormat.Png);

            fate.ApplyReport(dummy);
            Application.DoEvents();
            Capture(fateDlg, Path.Combine(outDir, "_ui_fate_filled.png"));
            fateDlg.Close();
        }

        f.ShowPanel("life");
        Application.DoEvents();
        Capture(f, Path.Combine(outDir, "_ui_life.png"));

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
