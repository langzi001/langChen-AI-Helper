using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace AIHelper.Pet;

/// <summary>猫 + 键盘预览窗：钩子驱动键帽下压/弹回。</summary>
public sealed class CatKeyboardForm : Form
{
    private readonly CatPalette palette;
    private readonly CatPose pose = new() { TailSway = 0.3f };
    private readonly Dictionary<int, float> travel = new();
    private readonly HashSet<int> held = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };

    public CatKeyboardForm(string type = "黄粽子")
    {
        palette = CatPalette.For(type);
        Text = AIHelper.Common.Ui.AppTitle;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(420, 520);
        DoubleBuffered = true;
        BackColor = Color.FromArgb(40, 44, 52);
        StartPosition = FormStartPosition.CenterScreen;
        timer.Tick += (_, __) =>
        {
            bool dirty = false;
            var keys = travel.Keys.ToArray();
            foreach (var vk in keys)
            {
                if (held.Contains(vk)) continue;
                float v = travel[vk] * 0.62f;
                if (v < 0.03f) { travel.Remove(vk); dirty = true; }
                else { travel[vk] = v; dirty = true; }
            }
            if (dirty) Invalidate();
        };
        Load += (_, __) =>
        {
            KeyboardHook.KeyDown += OnDown;
            KeyboardHook.KeyUp += OnUp;
            KeyboardHook.Start();
            timer.Start();
        };
        FormClosed += (_, __) =>
        {
            timer.Stop();
            KeyboardHook.KeyDown -= OnDown;
            KeyboardHook.KeyUp -= OnUp;
            KeyboardHook.Stop();
        };
    }

    public static void Run()
    {
        Application.EnableVisualStyles();
        Application.Run(new CatKeyboardForm());
    }

    private void OnDown(int vk)
    {
        if (!KeyboardRenderer.HasKey(vk)) return;
        held.Add(vk);
        travel[vk] = 1f;
        Invalidate();
    }

    private void OnUp(int vk)
    {
        held.Remove(vk);
        if (travel.ContainsKey(vk)) Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        var slot = KeyboardRenderer.Layout(ClientSize.Width, ClientSize.Height, 1f);
        var cat = new CatRenderer(g, palette, ClientSize.Width / 2f, slot.CatBaseY, slot.CatScale);
        cat.Draw(pose);
        var kb = new KeyboardRenderer(g, slot.KbX, slot.KbY, slot.KbW, slot.KbH);
        kb.Draw();
        kb.DrawKeyTravel(travel);
    }
}
