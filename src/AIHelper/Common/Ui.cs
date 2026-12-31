using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace AIHelper.Common;

/// <summary>
/// 现代页风控件：圆角按钮、导航卡片、输入框、页头。
/// 只改外观，返回的仍是 Button / TextBox / Label，调用方事件与属性不变。
/// </summary>
public static class Ui
{
    public static UiButton Button(string text, Color fill, Color hover, Point loc, Size size, Font? font = null, Color? fore = null)
    {
        var b = new UiButton
        {
            Text = text,
            BackColor = fill,
            HoverColor = hover,
            ForeColor = fore ?? Theme.Text,
            Font = font ?? Theme.FontBtnM,
            Size = size,
            Location = loc,
        };
        return b;
    }

    public static UiButton Ghost(string text, Point loc, Size size, Font? font = null)
    {
        var b = new UiButton
        {
            Text = text,
            Ghost = true,
            BackColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            ForeColor = Theme.Text,
            Font = font ?? Theme.FontBtnM,
            Size = size,
            Location = loc,
        };
        return b;
    }

    public static UiButton Nav(string text, Color accent, Point loc, Size size)
    {
        var b = new UiButton
        {
            Text = text,
            Nav = true,
            Accent = accent,
            BackColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            ForeColor = Theme.Text,
            Font = Theme.FontBtnM,
            Size = size,
            Location = loc,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        return b;
    }

    public static Label Title(string text, Point loc, int width = 414)
    {
        return new Label
        {
            Text = text,
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            Size = new Size(width, 34),
            Location = loc,
            TextAlign = ContentAlignment.MiddleLeft,
        };
    }

    public static Label Sub(string text, Point loc, int width = 414)
    {
        return new Label
        {
            Text = text,
            Font = Theme.FontSub,
            ForeColor = Theme.Sub,
            BackColor = Color.Transparent,
            Size = new Size(width, 22),
            Location = loc,
            TextAlign = ContentAlignment.MiddleLeft,
        };
    }

    public static Label Label(string text, Point loc, int width = 414)
    {
        return new Label
        {
            Text = text,
            Font = Theme.FontLbl,
            ForeColor = Theme.Sub,
            BackColor = Color.Transparent,
            Size = new Size(width, 18),
            Location = loc,
        };
    }

    public static Label Tip(Point loc, int width = 414)
    {
        return new Label
        {
            Text = "",
            Font = Theme.FontTip,
            ForeColor = Theme.Amber,
            BackColor = Color.Transparent,
            Size = new Size(width, 20),
            Location = loc,
        };
    }

    public static TextBox Input(Point loc, Size size, bool multiline = false)
    {
        int h = multiline ? size.Height : Math.Max(32, size.Height);
        var t = new TextBox
        {
            Font = Theme.FontLbl,
            BackColor = Theme.Input,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.None,
            Multiline = multiline,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
        };
        var pad = multiline ? new Padding(10, 8, 6, 8) : new Padding(10, 7, 10, 7);
        AttachChrome(t, loc, new Size(size.Width, h), pad);
        return t;
    }

    public static ComboBox Combo(Point loc, Size size, bool listOnly = false)
    {
        return new UiComboBox
        {
            DropDownStyle = listOnly ? ComboBoxStyle.DropDownList : ComboBoxStyle.DropDown,
            Font = Theme.FontLbl,
            Location = loc,
            Size = new Size(size.Width, Math.Max(32, size.Height)),
        };
    }

    public static UiTimePicker TimePicker(Point loc, Size size)
    {
        return new UiTimePicker
        {
            Location = loc,
            Size = new Size(size.Width, Math.Max(38, size.Height)),
        };
    }

    public static UiChip Chip(string text, Point loc, Size size)
    {
        return new UiChip
        {
            Text = text,
            Location = loc,
            Size = size,
        };
    }

    public static UiChrome Card(Point loc, Size size)
    {
        return new UiChrome
        {
            Location = loc,
            Size = size,
            Fill = Theme.Surface,
            BackColor = Theme.Surface,
            Radius = 12,
        };
    }

    public static RichTextBox RichInput(Point loc, Size size)
    {
        var rtb = new RichTextBox
        {
            Font = Theme.FontLbl,
            BackColor = Color.White,
            ForeColor = Color.Black,
            BorderStyle = BorderStyle.None,
            DetectUrls = false,
            ScrollBars = RichTextBoxScrollBars.Vertical,
        };
        AttachChrome(rtb, loc, size, new Padding(10, 8, 6, 8), Theme.White);
        return rtb;
    }

    /// <summary>
    /// 把无边框控件塞进圆角底托。调用方仍 Add(inner)；第一次 Parent 变化时自动改挂 chrome。
    /// </summary>
    internal static void AttachChrome(Control inner, Point loc, Size size, Padding padding, Color? fill = null)
    {
        var chrome = new UiChrome
        {
            Location = loc,
            Size = size,
            Fill = fill ?? Theme.Input,
            TabStop = false,
            Padding = padding,
        };
        inner.Dock = DockStyle.Fill;
        chrome.Controls.Add(inner);
        inner.GotFocus += (s, e) => chrome.Invalidate();
        inner.LostFocus += (s, e) => chrome.Invalidate();
        inner.Tag = chrome;
        inner.ParentChanged += (s, e) =>
        {
            if (inner.Parent == chrome || inner.Parent == null) return;
            var dest = inner.Parent;
            int idx = dest.Controls.GetChildIndex(inner);
            dest.Controls.Remove(inner);
            if (inner.Parent != chrome)
            {
                inner.Dock = DockStyle.Fill;
                chrome.Controls.Add(inner);
            }
            dest.Controls.Add(chrome);
            dest.Controls.SetChildIndex(chrome, idx);
        };
    }

    internal static void DrawChevron(Graphics g, Rectangle bounds)
    {
        int cx = bounds.X + bounds.Width / 2;
        int cy = bounds.Y + bounds.Height / 2 + 1;
        var pts = new[]
        {
            new Point(cx - 6, cy - 3),
            new Point(cx + 6, cy - 3),
            new Point(cx, cy + 5),
        };
        using var b = new SolidBrush(Theme.Text);
        g.FillPolygon(b, pts);
    }

    public const string AppTitle = "深辰 AI";

    public static void StyleDialog(Form dlg)
    {
        dlg.Text = AppTitle;
        dlg.BackColor = Theme.Bg;
        dlg.ForeColor = Theme.Text;
        dlg.Font = new Font("微软雅黑", 10f);
        dlg.FormBorderStyle = FormBorderStyle.FixedSingle;
        dlg.MaximizeBox = false;
        dlg.StartPosition = FormStartPosition.CenterScreen;
        try { dlg.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
    }

    /// <summary>打开子窗时隐藏父窗；子窗关闭后再把父窗唤回。</summary>
    public static void ShowChild(Form parent, Form child)
    {
        child.Text = AppTitle;
        try { if (parent.Icon != null) child.Icon = parent.Icon; } catch { }
        parent.Hide();
        child.FormClosed += (_, _) =>
        {
            if (parent.IsDisposed) return;
            parent.Show();
            parent.Activate();
            parent.BringToFront();
        };
        child.Show();
    }

    public static void StylePage(Panel p)
    {
        p.BackColor = Theme.Bg;
    }

    public static GraphicsPath Rounded(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(2, radius * 2);
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>圆角按钮：实心 / 幽灵 / 导航卡片。BackColor 仍可被业务逻辑改（如标点页灰↔绿）。</summary>
public class UiButton : Button
{
    public Color HoverColor { get; set; }
    public Color Accent { get; set; } = Theme.Blue;
    public bool Ghost { get; set; }
    public bool Nav { get; set; }
    public int Radius { get; set; } = 10;

    private bool _hover;
    private bool _press;

    public UiButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = Color.Transparent;
        FlatAppearance.MouseDownBackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        ForeColor = Theme.Text;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _press = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyRegion();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ApplyRegion();
    }

    private void ApplyRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = Ui.Rounded(new Rectangle(0, 0, Width, Height), Radius);
        Region?.Dispose();
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var parentBg = Parent?.BackColor ?? Theme.Bg;
        g.Clear(parentBg);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Ui.Rounded(rect, Radius);

        Color fill = (Ghost || Nav) ? Theme.Surface : BackColor;
        if (!Enabled) fill = Mix(fill, Theme.Bg, 0.45f);
        else if (_press) fill = Darken(fill, 0.12f);
        else if (_hover) fill = (Ghost || Nav) ? Theme.SurfaceHover : Lighten(fill, 0.10f);

        using (var b = new SolidBrush(fill))
            g.FillPath(b, path);

        using (var pen = new Pen(Ghost || Nav
            ? (_hover ? Lighten(Theme.Border, 0.15f) : Theme.Border)
            : Color.FromArgb(40, 0, 0, 0), 1f))
            g.DrawPath(pen, path);

        if (Nav)
        {
            using var accentPath = new GraphicsPath();
            var ar = new Rectangle(0, 8, 4, Height - 17);
            using var ap = Ui.Rounded(ar, 2);
            using var ab = new SolidBrush(Enabled ? Accent : Mix(Accent, Theme.Bg, 0.4f));
            g.FillPath(ab, ap);
        }

        var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        flags |= Nav ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        var textRect = Nav
            ? new Rectangle(16, 0, Width - 24, Height)
            : new Rectangle(4, 0, Width - 8, Height);
        var textColor = Enabled ? ForeColor : Mix(ForeColor, Theme.Bg, 0.4f);
        TextRenderer.DrawText(g, Text, Font, textRect, textColor, flags);
    }

    private static Color Lighten(Color c, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(c.A,
            (int)(c.R + (255 - c.R) * t),
            (int)(c.G + (255 - c.G) * t),
            (int)(c.B + (255 - c.B) * t));
    }

    private static Color Darken(Color c, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(c.A, (int)(c.R * (1f - t)), (int)(c.G * (1f - t)), (int)(c.B * (1f - t)));
    }

    private static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}

/// <summary>圆角输入底托：表面色 + 边框 + 焦点描边。</summary>
public sealed class UiChrome : Panel
{
    public int Radius { get; set; } = 8;
    public Color Fill { get; set; } = Theme.Input;
    public bool ShowChevron { get; set; }

    public UiChrome()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using var path = Ui.Rounded(new Rectangle(0, 0, Width, Height), Radius);
        Region?.Dispose();
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Ui.Rounded(rect, Radius);
        using (var b = new SolidBrush(Fill))
            g.FillPath(b, path);

        bool focus = ContainsFocus;
        using var pen = new Pen(focus ? Theme.Blue : Theme.Border, focus ? 1.5f : 1f);
        g.DrawPath(pen, path);

        if (ShowChevron)
            Ui.DrawChevron(g, new Rectangle(Width - 26, 0, 20, Height));
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (ShowChevron && (m.Msg == 0x000F || m.Msg == 0x0318) && Width > 0)
        {
            using var g = Graphics.FromHwnd(Handle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var cover = new SolidBrush(Fill);
            g.FillRectangle(cover, Width - 26, 4, 22, Height - 8);
            Ui.DrawChevron(g, new Rectangle(Width - 26, 0, 20, Height));
        }
    }
}

/// <summary>
/// 现代样式下拉：保留原生展开/输入/自动完成，只改外观。
/// 下拉按钮仍在控件内，可点开列表。
/// </summary>
public sealed class UiComboBox : ComboBox
{
    public UiComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        IntegralHeight = false;
        ItemHeight = 26;
        DropDownHeight = 280;
        BackColor = Theme.Input;
        ForeColor = Theme.Text;
        Font = Theme.FontLbl;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            SetWindowTheme(Handle, "", "");
            var info = ComboInfo();
            if (info.hwndItem != IntPtr.Zero)
                SetWindowTheme(info.hwndItem, "", "");
        }
        catch { }
        LayoutEdit();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutEdit();
    }

    private void LayoutEdit()
    {
        if (!IsHandleCreated || DropDownStyle != ComboBoxStyle.DropDown) return;
        try
        {
            var info = ComboInfo();
            if (info.hwndItem == IntPtr.Zero || info.hwndItem == Handle) return;
            int w = Math.Max(8, Width - DropHit - 6);
            int h = Math.Max(8, Height - 8);
            SetWindowPos(info.hwndItem, IntPtr.Zero, 8, 4, w, h, 0x0010 | 0x0004);
        }
        catch { }
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        var g = e.Graphics;
        bool edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
        bool sel = (e.State & DrawItemState.Selected) != 0 && !edit;
        Color bg = edit ? Theme.Input : (sel ? Color.FromArgb(55, 59, 130, 246) : Theme.Surface);
        using (var b = new SolidBrush(bg))
            g.FillRectangle(b, e.Bounds);
        if (e.Index < 0) return;
        var text = GetItemText(Items[e.Index]);
        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        int x = edit ? 8 : 10;
        TextRenderer.DrawText(g, text, Font,
            new Rectangle(e.Bounds.X + x, e.Bounds.Y, Math.Max(8, e.Bounds.Width - x - (edit ? DropHit : 8)), e.Bounds.Height),
            Theme.Text, flags);
    }

    private const int DropHit = 48;

    protected override void OnDropDown(EventArgs e)
    {
        DropDownWidth = Math.Max(Width, 80);
        base.OnDropDown(e);
        try
        {
            var info = ComboInfo();
            if (info.hwndList != IntPtr.Zero)
                SetWindowTheme(info.hwndList, "", "");
        }
        catch { }
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_LBUTTONDOWN = 0x0201;
        const int WM_LBUTTONDBLCLK = 0x0203;
        const int WM_LBUTTONUP = 0x0202;
        if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK)
        {
            int x = unchecked((short)(long)m.LParam);
            if (x >= Width - DropHit)
            {
                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed) return;
                    DroppedDown = !DroppedDown;
                }));
                return;
            }
        }
        if (m.Msg == WM_LBUTTONUP)
        {
            int x = unchecked((short)(long)m.LParam);
            if (x >= Width - DropHit) return;
        }

        base.WndProc(ref m);
        if (m.Msg == 0x000F || m.Msg == 0x0318)
            PaintChrome();
    }

    private void PaintChrome()
    {
        if (!IsHandleCreated || Width <= 0 || Height <= 0) return;
        using var g = Graphics.FromHwnd(Handle);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Ui.Rounded(rect, 8);
        using var pen = new Pen(Focused || ContainsFocus ? Theme.Blue : Theme.Border, 1f);
        g.DrawPath(pen, path);

        var btn = new Rectangle(Width - DropHit, 1, DropHit - 2, Height - 3);
        using (var b = new SolidBrush(Theme.Input))
            g.FillRectangle(b, btn);
        Ui.DrawChevron(g, new Rectangle(Width - 32, 0, 28, Height));
    }

    private COMBOBOXINFO ComboInfo()
    {
        var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf<COMBOBOXINFO>() };
        GetComboBoxInfo(Handle, ref info);
        return info;
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

    [DllImport("user32.dll")]
    private static extern bool GetComboBoxInfo(IntPtr hwndCombo, ref COMBOBOXINFO pcbi);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct COMBOBOXINFO
    {
        public int cbSize;
        public RECT rcItem;
        public RECT rcButton;
        public int stateButton;
        public IntPtr hwndCombo;
        public IntPtr hwndItem;
        public IntPtr hwndList;
    }
}

/// <summary>胶囊开关：点一下选中/取消，外观跟网页 chip 接近。</summary>
public sealed class UiChip : Control
{
    private bool _checked;
    private bool _hover;
    private bool _press;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? CheckedChanged;

    public UiChip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        Font = Theme.FontBtnS;
        ForeColor = Theme.Text;
        Size = new Size(48, 32);
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { _press = true; Focus(); Invalidate(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_press && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            Checked = !Checked;
        _press = false;
        Invalidate();
        base.OnMouseUp(e);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter) { Checked = !Checked; e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Ui.Rounded(rect, Height / 2);
        Color fill = _checked ? Theme.Blue : Theme.Input;
        if (_press) fill = Darken(fill, 0.12f);
        else if (_hover && !_checked) fill = Theme.SurfaceHover;
        using (var b = new SolidBrush(fill))
            g.FillPath(b, path);
        using (var pen = new Pen(_checked ? Theme.Blue : Theme.Border, 1f))
            g.DrawPath(pen, path);

        var fc = _checked ? Theme.White : Theme.Text;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), fc,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static Color Darken(Color c, float t)
        => Color.FromArgb(c.A, (int)(c.R * (1f - t)), (int)(c.G * (1f - t)), (int)(c.B * (1f - t)));
}

/// <summary>时分选择：点小时/分钟，滚轮或右侧箭头改值，也可直接键入数字。</summary>
public sealed class UiTimePicker : Control
{
    private int _hour;
    private int _minute;
    private int _part; // 0=时 1=分
    private bool _hoverUp, _hoverDown;
    private string _typed = "";
    private System.Windows.Forms.Timer? _repeat;
    private int _repeatDir;

    public DateTime Value
    {
        get => DateTime.Today.Add(new TimeSpan(_hour, _minute, 0));
        set
        {
            int h = Math.Clamp(value.Hour, 0, 23);
            int m = Math.Clamp(value.Minute, 0, 59);
            if (h == _hour && m == _minute) return;
            _hour = h;
            _minute = m;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? ValueChanged;

    public UiTimePicker()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Font = Theme.FontBtn;
        ForeColor = Theme.Text;
        Size = new Size(190, 38);
        TabStop = true;
        Cursor = Cursors.IBeam;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) StopRepeat();
        base.Dispose(disposing);
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { _typed = ""; Invalidate(); base.OnLostFocus(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (UpRect.Contains(e.Location)) { Bump(1); StartRepeat(1); }
        else if (DownRect.Contains(e.Location)) { Bump(-1); StartRepeat(-1); }
        else _part = HourRect.Contains(e.Location) ? 0 : 1;
        _typed = "";
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e) { StopRepeat(); base.OnMouseUp(e); }
    protected override void OnMouseLeave(EventArgs e)
    {
        _hoverUp = _hoverDown = false;
        StopRepeat();
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool u = UpRect.Contains(e.Location), d = DownRect.Contains(e.Location);
        Cursor = (u || d) ? Cursors.Hand : Cursors.IBeam;
        if (u != _hoverUp || d != _hoverDown) { _hoverUp = u; _hoverDown = d; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Focus();
        Bump(e.Delta > 0 ? 1 : -1);
        if (e is HandledMouseEventArgs he) he.Handled = true;
        base.OnMouseWheel(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Up) { Bump(1); e.Handled = true; }
        else if (e.KeyCode == Keys.Down) { Bump(-1); e.Handled = true; }
        else if (e.KeyCode == Keys.Left) { _part = 0; _typed = ""; Invalidate(); e.Handled = true; }
        else if (e.KeyCode == Keys.Right) { _part = 1; _typed = ""; Invalidate(); e.Handled = true; }
        else if (e.KeyCode is >= Keys.D0 and <= Keys.D9) TypeDigit((char)('0' + (e.KeyCode - Keys.D0)));
        else if (e.KeyCode is >= Keys.NumPad0 and <= Keys.NumPad9) TypeDigit((char)('0' + (e.KeyCode - Keys.NumPad0)));
        base.OnKeyDown(e);
    }

    private void TypeDigit(char c)
    {
        _typed += c;
        if (_part == 0)
        {
            int n = int.Parse(_typed);
            if (_typed.Length == 1 && n > 2) { SetHour(n); _part = 1; _typed = ""; }
            else if (_typed.Length >= 2) { SetHour(Math.Clamp(n, 0, 23)); _part = 1; _typed = ""; }
            else Invalidate();
        }
        else
        {
            int n = int.Parse(_typed);
            if (_typed.Length == 1 && n > 5) { SetMinute(n); _typed = ""; }
            else if (_typed.Length >= 2) { SetMinute(Math.Clamp(n, 0, 59)); _typed = ""; }
            else Invalidate();
        }
    }

    private void Bump(int dir)
    {
        if (_part == 0) SetHour((_hour + dir + 24) % 24);
        else SetMinute((_minute + dir + 60) % 60);
        _typed = "";
    }

    private void SetHour(int h)
    {
        h = Math.Clamp(h, 0, 23);
        if (_hour == h) { Invalidate(); return; }
        _hour = h;
        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SetMinute(int m)
    {
        m = Math.Clamp(m, 0, 59);
        if (_minute == m) { Invalidate(); return; }
        _minute = m;
        Invalidate();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void StartRepeat(int dir)
    {
        _repeatDir = dir;
        _repeat ??= new System.Windows.Forms.Timer();
        _repeat.Tick -= RepeatTick;
        _repeat.Tick += RepeatTick;
        _repeat.Interval = 380;
        _repeat.Start();
    }

    private void RepeatTick(object? sender, EventArgs e)
    {
        Bump(_repeatDir);
        if (_repeat != null) _repeat.Interval = 70;
    }

    private void StopRepeat()
    {
        if (_repeat == null) return;
        _repeat.Stop();
        _repeat.Tick -= RepeatTick;
    }

    private Rectangle HourRect => new(10, 4, 52, Height - 8);
    private Rectangle MinuteRect => new(78, 4, 52, Height - 8);
    private Rectangle SpinRect => new(Width - 30, 4, 22, Height - 8);
    private Rectangle UpRect => new(Width - 30, 4, 22, (Height - 8) / 2);
    private Rectangle DownRect => new(Width - 30, 4 + (Height - 8) / 2, 22, (Height - 8) / 2);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent?.BackColor ?? Theme.Bg);

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Ui.Rounded(rect, 8);
        using (var b = new SolidBrush(Theme.Input))
            g.FillPath(b, path);
        using (var pen = new Pen(Focused ? Theme.Blue : Theme.Border, Focused ? 1.5f : 1f))
            g.DrawPath(pen, path);

        PaintPart(g, HourRect, $"{_hour:D2}", _part == 0 && Focused);
        TextRenderer.DrawText(g, ":", Font, new Rectangle(58, 0, 22, Height), Theme.Sub,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        PaintPart(g, MinuteRect, $"{_minute:D2}", _part == 1 && Focused);

        PaintTri(g, UpRect, true, _hoverUp);
        PaintTri(g, DownRect, false, _hoverDown);
    }

    private static void PaintPart(Graphics g, Rectangle r, string text, bool on)
    {
        if (on)
        {
            using var p = Ui.Rounded(r, 6);
            using var b = new SolidBrush(Color.FromArgb(40, 59, 130, 246));
            g.FillPath(b, p);
        }
        TextRenderer.DrawText(g, text, Theme.FontBtn, r, on ? Theme.White : Theme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static void PaintTri(Graphics g, Rectangle r, bool up, bool hover)
    {
        int cx = r.X + r.Width / 2;
        int cy = r.Y + r.Height / 2;
        Point[] pts = up
            ? new[] { new Point(cx, cy - 4), new Point(cx - 5, cy + 3), new Point(cx + 5, cy + 3) }
            : new[] { new Point(cx, cy + 4), new Point(cx - 5, cy - 3), new Point(cx + 5, cy - 3) };
        using var b = new SolidBrush(hover ? Theme.Text : Theme.Sub);
        g.FillPolygon(b, pts);
    }
}
