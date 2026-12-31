// 离线渲染测试：把矢量猫渲染成 PNG，用于验证形象。
// 编译后运行：AI-Helper.exe --render <输出目录>
using System.Drawing;
using System.Drawing.Imaging;
using AIHelper.Pet;

namespace AIHelper;

public static class RenderTest
{
    public static void Run(string outDir)
    {
        Directory.CreateDirectory(outDir);

        var palettes = new (string code, string name, CatPalette pal)[]
        {
            ("orange", "黄粽子", CatPalette.OrangeTabby()),
            ("black", "黑猫", CatPalette.Black()),
            ("siamese", "暹罗猫", CatPalette.Siamese()),
            ("wangcai", "旺财", CatPalette.Wangcai()),
            ("cow", "奶牛猫", CatPalette.Cow()),
            ("ragdoll", "布偶猫", CatPalette.Ragdoll()),
            ("bengal", "豹猫", CatPalette.Bengal()),
            ("tabby", "狸花猫", CatPalette.TabbyCat()),
        };

        // 1) 合图：8 只猫 4 列 x 2 行
        int cols = 4, rows = 2;
        int cellW = 260, cellH = 300;
        using (var bmp = new Bitmap(cols * cellW, rows * cellH))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(40, 44, 52));
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            for (int i = 0; i < palettes.Length; i++)
            {
                int cx0 = i % cols, cy0 = i / cols;
                int x = cx0 * cellW, y = cy0 * cellH;
                var renderer = new CatRenderer(g, palettes[i].pal, centerX: x + cellW / 2f, baseY: y + cellH - 24f, scale: 1.15f);
                renderer.Draw(new CatPose { Blink = 0f, TailSway = 0.3f });
                using var f = new Font("微软雅黑", 14f, FontStyle.Bold);
                g.DrawString(palettes[i].name, f, Brushes.White, x + 12, y + 12);
            }
            bmp.Save(Path.Combine(outDir, "_cat_all.png"), ImageFormat.Png);
        }

        // 2) 单只大图：每只猫单独渲染，便于精细对比
        foreach (var (code, name, pal) in palettes)
        {
            using var bmp = new Bitmap(360, 400);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.FromArgb(40, 44, 52));
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            var renderer = new CatRenderer(g, pal, centerX: 180f, baseY: 380f, scale: 1.55f);
            renderer.Draw(new CatPose { Blink = 0f, TailSway = 0.3f });
            bmp.Save(Path.Combine(outDir, $"_cat_{code}.png"), ImageFormat.Png);
        }

        // 3) 猫 + HTML 键盘成品图（复刻 PetForm 键盘场景：220x250，scale=petSize/100）
        {
            int W = 220, H = 250;
            using var bmp = new Bitmap(W, H);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.FromArgb(40, 44, 52));
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float scale = 100 / 100f;   // petSize = 100%
            var slot = KeyboardRenderer.BindToCat(scale, W, H, W / 2f);
            var cat = new CatRenderer(g, CatPalette.OrangeTabby(), W / 2f, slot.CatBaseY, slot.CatScale);
            cat.Draw(new CatPose { Blink = 0f, TailSway = 0.3f });
            var kb = new KeyboardRenderer(g, slot.KbX, slot.KbY, slot.KbW, slot.KbH);
            kb.Draw();
            PetForm.PaintKeyBubble(g, "A", W * 0.52f, slot.CatBaseY - 72f, scale, 1f, W, H);
            PetForm.PaintKeyBubble(g, "Shift", W * 0.28f, slot.CatBaseY - 28f, scale, 1f, W, H);
            bmp.Save(Path.Combine(outDir, "_cat_keyboard.png"), ImageFormat.Png);
        }
    }

    /// <summary>打开猫+键盘窗口，敲真实键盘可看到键帽下压弹回。</summary>
    public static void RunLive() => CatKeyboardForm.Run();
}
