using System.Drawing;
using System.Drawing.Drawing2D;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>工作钟：配置页 + 悬浮球/卡片弹框。</summary>
public class ClockPage
{
    private readonly MainForm host;

    // 配置页控件
    private readonly Panel panelConfig;
    private readonly Dictionary<string, CheckBox> dayChecks = new();
    private DateTimePicker dtStart = null!;
    private DateTimePicker dtEnd = null!;
    private ComboBox cmbFontColor = null!;
    private ComboBox cmbBgColor = null!;
    private TextBox txtPayday = null!;
    private TextBox txtIncome = null!;
    private Label lblTip = null!;

    // 悬浮球 + 卡片（static：托盘可跨页面实例控制同一份工作钟）
    private static Form? ballForm;
    private static Form? cardForm;
    private static System.Windows.Forms.Timer? timer;
    private static Label? timeVal;   // 大号倒计时
    private static Label? friVal;    // 距周五
    private static Label? payVal;    // 距发薪
    private static Label? earnVal;   // 今天赚了

    /// <summary>工作钟是否正在运行（悬浮球存在且未销毁）。</summary>
    public static bool IsRunning => ballForm != null && !ballForm.IsDisposed;

    public ClockPage(MainForm host)
    {
        this.host = host;
        panelConfig = BuildConfigPanel();

        dtStart = (DateTimePicker)panelConfig.Controls.Find("dtStart", false)[0];
        dtEnd = (DateTimePicker)panelConfig.Controls.Find("dtEnd", false)[0];
        cmbFontColor = (ComboBox)panelConfig.Controls.Find("cmbFontColor", false)[0];
        cmbBgColor = (ComboBox)panelConfig.Controls.Find("cmbBgColor", false)[0];
        txtPayday = (TextBox)panelConfig.Controls.Find("txtPayday", false)[0];
        txtIncome = (TextBox)panelConfig.Controls.Find("txtIncome", false)[0];
        lblTip = (Label)panelConfig.Controls.Find("lblTip", false)[0];

        LoadConfigForm();
    }

    /// <summary>显示配置页（从生活板块进入）。</summary>
    public void ShowConfig()
    {
        LoadConfigForm();
        host.ShowPanel("life");
        // 配置页作为独立窗体弹出更直观
        var dlg = new Form
        {
            Text = "工作钟配置", Size = new Size(470, 620),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedSingle,
            MaximizeBox = false, BackColor = Theme.Bg, Font = new Font("微软雅黑", 10f)
        };
        Win32.MarkToolWindow(dlg);   // 不占任务栏 & 不进 Alt+Tab

        // 把配置 panel 从 host 移到弹窗
        panelConfig.Parent?.Controls.Remove(panelConfig);
        dlg.Controls.Add(panelConfig);

        dlg.FormClosed += (s, e) => { /* 弹窗关闭，panel 不归位（下次重建） */ };
        dlg.ShowDialog(host);
    }

    private Panel BuildConfigPanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };

        var lblTitle = new Label
        {
            Text = "工作钟配置", Font = Theme.FontPanel, ForeColor = Theme.White,
            BackColor = Theme.Bg, Size = new Size(430, 30), Location = new Point(20, 10),
            TextAlign = ContentAlignment.MiddleCenter
        };
        p.Controls.Add(lblTitle);

        // 工作日多选
        p.Controls.Add(MakeLabel("工作日", new Point(20, 46)));
        string[] days = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
        for (int i = 0; i < days.Length; i++)
        {
            var chk = new CheckBox
            {
                Text = days[i], Name = "day_" + days[i], Font = Theme.FontLbl,
                ForeColor = Theme.White, BackColor = Theme.Bg,
                Size = new Size(58, 22), Location = new Point(20 + (i % 7) * 58, 64)
            };
            dayChecks[days[i]] = chk;
            p.Controls.Add(chk);
        }

        // 上下班时间
        p.Controls.Add(MakeLabel("上班时间", new Point(20, 92)));
        dtStart = new DateTimePicker
        {
            Name = "dtStart", Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm",
            ShowUpDown = true, Font = Theme.FontLbl, Size = new Size(190, 26), Location = new Point(20, 110)
        };
        p.Controls.Add(dtStart);

        p.Controls.Add(MakeLabel("下班时间", new Point(244, 92)));
        dtEnd = new DateTimePicker
        {
            Name = "dtEnd", Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm",
            ShowUpDown = true, Font = Theme.FontLbl, Size = new Size(190, 26), Location = new Point(244, 110)
        };
        p.Controls.Add(dtEnd);

        // 颜色
        p.Controls.Add(MakeLabel("字体颜色", new Point(20, 140)));
        cmbFontColor = new ComboBox
        {
            Name = "cmbFontColor", DropDownStyle = ComboBoxStyle.DropDown, Font = Theme.FontLbl,
            Size = new Size(190, 26), Location = new Point(20, 158)
        };
        cmbFontColor.Items.AddRange(ClockColors.Names);
        p.Controls.Add(cmbFontColor);

        p.Controls.Add(MakeLabel("背景颜色", new Point(244, 140)));
        cmbBgColor = new ComboBox
        {
            Name = "cmbBgColor", DropDownStyle = ComboBoxStyle.DropDown, Font = Theme.FontLbl,
            Size = new Size(190, 26), Location = new Point(244, 158)
        };
        cmbBgColor.Items.AddRange(ClockColors.Names);
        p.Controls.Add(cmbBgColor);

        // 发薪日 + 每日收入
        p.Controls.Add(MakeLabel("发薪日（1-31）", new Point(20, 190)));
        txtPayday = new TextBox
        {
            Name = "txtPayday", Font = Theme.FontLbl, BackColor = Theme.Input, ForeColor = Theme.White,
            BorderStyle = BorderStyle.FixedSingle, Size = new Size(190, 26), Location = new Point(20, 208)
        };
        p.Controls.Add(txtPayday);

        p.Controls.Add(MakeLabel("每日收入（元）", new Point(244, 190)));
        txtIncome = new TextBox
        {
            Name = "txtIncome", Font = Theme.FontLbl, BackColor = Theme.Input, ForeColor = Theme.White,
            BorderStyle = BorderStyle.FixedSingle, Size = new Size(190, 26), Location = new Point(244, 208)
        };
        p.Controls.Add(txtIncome);

        // 开启工作钟按钮
        var btnStart = new Button
        {
            Text = "保存并开启工作钟", FlatStyle = FlatStyle.Flat, BackColor = Theme.Green, ForeColor = Theme.White,
            Font = Theme.FontBtnM, Size = new Size(414, 44), Location = new Point(20, 246), Cursor = Cursors.Hand
        };
        btnStart.FlatAppearance.BorderSize = 0;
        btnStart.Click += (s, e) => { if (SaveConfig()) StartClock(); };
        p.Controls.Add(btnStart);

        lblTip = new Label
        {
            Name = "lblTip", Text = "", Font = Theme.FontTip, ForeColor = Theme.Amber, BackColor = Theme.Bg,
            Size = new Size(430, 24), Location = new Point(20, 296), TextAlign = ContentAlignment.MiddleCenter
        };
        p.Controls.Add(lblTip);

        var btnClose = new Button
        {
            Text = "关闭", FlatStyle = FlatStyle.Flat, BackColor = Theme.Gray, ForeColor = Theme.White,
            Font = Theme.FontBtnM, Size = new Size(414, 44), Location = new Point(20, 328), Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Click += (s, e) => { panelConfig.FindForm()?.Close(); };
        p.Controls.Add(btnClose);

        return p;
    }

    private void LoadConfigForm()
    {
        var cfg = ConfigService.LoadClockConfig();
        if (cfg == null) return;

        foreach (var d in dayChecks.Keys) dayChecks[d].Checked = cfg.workDays.Contains(d);

        if (TimeSpan.TryParse(cfg.workStart, out var ts)) dtStart.Value = DateTime.Today.Add(ts);
        if (TimeSpan.TryParse(cfg.workEnd, out var te)) dtEnd.Value = DateTime.Today.Add(te);

        cmbFontColor.Text = HexToName(cfg.fontColor);
        cmbBgColor.Text = HexToName(cfg.bgColor);
        txtPayday.Text = cfg.payday.ToString();
        txtIncome.Text = cfg.dailyIncome.ToString();
    }

    private bool SaveConfig()
    {
        var workDays = new List<string>();
        foreach (var d in dayChecks.Keys) if (dayChecks[d].Checked) workDays.Add(d);
        if (workDays.Count == 0) { lblTip.Text = "请至少选择一个工作日"; return false; }

        if (!int.TryParse(txtPayday.Text, out var payday) || payday < 1 || payday > 31)
        { lblTip.Text = "发薪日需为 1-31 的整数"; return false; }

        if (!double.TryParse(txtIncome.Text, out var income) || income < 0)
        { lblTip.Text = "每日收入格式有误"; return false; }

        var cfg = new ClockConfig
        {
            workDays = workDays,
            workStart = dtStart.Value.ToString("HH:mm"),
            workEnd = dtEnd.Value.ToString("HH:mm"),
            fontColor = NameToHex(cmbFontColor.Text),
            bgColor = NameToHex(cmbBgColor.Text),
            payday = payday,
            dailyIncome = income
        };

        if (!ConfigService.SaveClockConfig(cfg)) { lblTip.Text = "配置写入失败，请重试"; return false; }
        lblTip.Text = "配置已保存";
        return true;
    }

    // ================= 悬浮球 + 卡片 =================
    /// <summary>开启工作钟悬浮球（托盘可跨实例直接调用）。</summary>
    public static void StartClock()
    {
        StopClock();
        var cfg = ConfigService.LoadClockConfig();
        if (cfg == null) return;

        var screen = Screen.PrimaryScreen!.WorkingArea;

        // 悬浮球：背景色设为球的颜色，避免抗锯齿边缘混合出黑边
        var ballBase = Theme.FromHex(cfg.bgColor) ?? Theme.Amber;
        ballForm = new Form
        {
            FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
            ShowInTaskbar = false, TopMost = true, BackColor = ballBase,
            Size = new Size(44, 44), Location = new Point(screen.Right - 60, screen.Bottom - 80)
        };
        Win32.MarkToolWindow(ballForm);   // 悬浮球不进任务栏 & Alt+Tab
        SetRoundRegion(ballForm, 44);
        ballForm.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var baseColor = Theme.FromHex(cfg.bgColor) ?? Theme.Amber;

            // 填满整个 44x44 圆形区域，杜绝黑边
            var rect = new Rectangle(0, 0, ballForm.Width, ballForm.Height);
            using var path = new GraphicsPath();
            path.AddEllipse(rect);

            // 径向渐变模拟球体立体感：高光偏左上（亮）→ 边缘（暗）
            using var pgb = new PathGradientBrush(path)
            {
                CenterColor = Blend(baseColor, Color.White, 0.45f),
                SurroundColors = new[] { Blend(baseColor, Color.Black, 0.45f) },
                CenterPoint = new PointF(rect.Width * 0.36f, rect.Height * 0.32f)
            };
            g.FillPath(pgb, path);

            // 左上高光点，强化球面反光
            using var hl = new SolidBrush(Color.FromArgb(150, 255, 255, 255));
            g.FillEllipse(hl, rect.Width * 0.24f, rect.Height * 0.18f, rect.Width * 0.30f, rect.Height * 0.26f);
            using var hl2 = new SolidBrush(Color.FromArgb(70, 255, 255, 255));
            g.FillEllipse(hl2, rect.Width * 0.40f, rect.Height * 0.10f, rect.Width * 0.16f, rect.Height * 0.12f);
        };
        ballForm.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) OnBallDragStart(); };
        ballForm.MouseMove += (s, e) => OnBallDragMove(e);
        ballForm.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) OnBallClick(); };
        ballForm.MouseEnter += (s, e) => ShowCard(cfg);
        ballForm.Show();

        // 卡片：控件布局（对齐旧版样式）+ 圆角 Region 去黑边
        var cardBg = Theme.FromHex(cfg.bgColor) ?? Theme.Bg;
        var cardFg = Theme.FromHex(cfg.fontColor) ?? Theme.White;

        // 推导三个小盒子的配色（对齐旧版：背景亮→浅灰盒+深字；背景暗→微亮盒+浅字）
        double lum = 0.299 * cardBg.R + 0.587 * cardBg.G + 0.114 * cardBg.B;
        Color boxColor, labelColor, valueColor;
        if (lum >= 128)
        {
            boxColor = Color.FromArgb(245, 245, 245);
            labelColor = Color.FromArgb(120, 120, 120);
            valueColor = Color.FromArgb(30, 30, 30);
        }
        else
        {
            boxColor = Color.FromArgb(Math.Min(255, cardBg.R + 18), Math.Min(255, cardBg.G + 18), Math.Min(255, cardBg.B + 18));
            labelColor = Color.FromArgb(190, 190, 190);
            valueColor = cardFg;
        }

        cardForm = new Form
        {
            FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
            ShowInTaskbar = false, TopMost = true, BackColor = cardBg,
            Size = new Size(272, 200)
        };
        Win32.MarkToolWindow(cardForm);   // 卡片不进任务栏 & Alt+Tab
        SetControlRoundRegion(cardForm, 16);

        // 顶部小字「距离下班还有」
        var topLbl = new Label
        {
            Text = "距离下班还有", Font = new Font("微软雅黑", 8f),
            ForeColor = cardFg, BackColor = Color.Transparent, AutoSize = true,
            Location = new Point(18, 9)
        };
        cardForm.Controls.Add(topLbl);

        // 大号倒计时 HH:MM:SS
        timeVal = new Label
        {
            Text = "--:--:--", Font = new Font("微软雅黑", 22f, FontStyle.Bold),
            ForeColor = cardFg, BackColor = Color.Transparent, AutoSize = true,
            Location = new Point(16, 25)
        };
        cardForm.Controls.Add(timeVal);

        // 三个小盒子：周五 / 发薪 / 今天赚了
        int cardY = 84, cardH1 = 104, cardGap = 8, padX = 12;
        int cardW1 = (272 - padX * 2 - cardGap * 2) / 3;
        int x = padX;

        // 每项：顶部标签 / 中间数值字号 / 底部单位
        var items = new[]
        {
            ("周五", 13f, "天"),
            ("发薪", 13f, "天"),
            ("今天赚了", 11f, "元"),
        };
        for (int i = 0; i < items.Length; i++)
        {
            var (top, fsize, unit) = items[i];
            var box = new Panel
            {
                Location = new Point(x, cardY), Size = new Size(cardW1, cardH1), BackColor = boxColor
            };
            cardForm.Controls.Add(box);
            SetControlRoundRegion(box, 10);

            // 顶部标签
            var tl = new Label
            {
                Text = top, Font = new Font("微软雅黑", 8f), ForeColor = labelColor, BackColor = boxColor,
                Location = new Point(0, 0), Size = new Size(cardW1, 28), TextAlign = ContentAlignment.MiddleCenter, AutoSize = false
            };
            box.Controls.Add(tl);

            // 中间数值
            var tv = new Label
            {
                Text = "-", Font = new Font("微软雅黑", fsize, FontStyle.Bold), ForeColor = valueColor, BackColor = boxColor,
                Location = new Point(0, 36), Size = new Size(cardW1, 28), TextAlign = ContentAlignment.MiddleCenter, AutoSize = false
            };
            box.Controls.Add(tv);

            // 底部单位
            var tu = new Label
            {
                Text = unit, Font = new Font("微软雅黑", 8f), ForeColor = labelColor, BackColor = boxColor,
                Location = new Point(0, 76), Size = new Size(cardW1, 28), TextAlign = ContentAlignment.MiddleCenter, AutoSize = false
            };
            box.Controls.Add(tu);

            if (i == 0) friVal = tv;
            else if (i == 1) payVal = tv;
            else earnVal = tv;

            x += cardW1 + cardGap;
        }

        timer = new System.Windows.Forms.Timer { Interval = 200 };
        timer.Tick += (s, e) =>
        {
            if (ballForm == null || ballForm.IsDisposed) { StopClock(); return; }
            // 检测鼠标是否离开球体区域（用于收起卡片）
            if (!IsMouseOverBall() && cardForm != null && cardForm.Visible)
                cardForm.Visible = false;
            if (cardForm != null && cardForm.Visible)
            {
                UpdateCardDisplay(cfg);
                PositionCard();
            }
        };
        timer.Start();
    }

    private static Point ballDragOffset = Point.Empty;
    private static bool ballDragging = false;

    private static void OnBallDragStart()
    {
        ballDragging = false;
        ballDragOffset = new Point(Cursor.Position.X - ballForm!.Left, Cursor.Position.Y - ballForm.Top);
    }

    private static void OnBallDragMove(MouseEventArgs e)
    {
        if (ballForm == null || e.Button != MouseButtons.Left) return;
        ballDragging = true;
        ballForm.Location = new Point(Cursor.Position.X - ballDragOffset.X, Cursor.Position.Y - ballDragOffset.Y);
    }

    private static void OnBallClick()
    {
        if (!ballDragging)
        {
            // 单击关闭
            StopClock();
        }
        ballDragging = false;
    }

    private static void ShowCard(ClockConfig cfg)
    {
        if (cardForm == null || cardForm.IsDisposed) return;
        UpdateCardDisplay(cfg);
        PositionCard();
        cardForm.Show();
        ballForm?.BringToFront();
    }

    private static void PositionCard()
    {
        if (ballForm == null || cardForm == null) return;
        var screen = Screen.PrimaryScreen!.WorkingArea;
        // 卡片在球的正上方（可偏上，不一定是正上方），与球水平居中
        int x = ballForm.Left + (ballForm.Width - cardForm.Width) / 2;
        // 越界则贴边
        if (x < screen.Left) x = screen.Left;
        if (x + cardForm.Width > screen.Right) x = screen.Right - cardForm.Width;
        // 上方放不下则放到球下方
        int y = ballForm.Top - cardForm.Height - 8;
        if (y < screen.Top) y = ballForm.Bottom + 8;
        if (y + cardForm.Height > screen.Bottom) y = screen.Bottom - cardForm.Height;
        cardForm.Location = new Point(x, y);
    }

    private static bool IsMouseOverBall()
    {
        if (ballForm == null || ballForm.IsDisposed) return false;
        var r = ballForm.Bounds;
        r.Inflate(6, 6);
        return r.Contains(Cursor.Position);
    }

    /// <summary>刷新卡片数值（对齐旧版：大倒计时 + 三个纯数字）。</summary>
    private static void UpdateCardDisplay(ClockConfig cfg)
    {
        if (timeVal == null) return;

        // 大号倒计时 HH:MM:SS（休息日/已下班显示 00:00:00）
        timeVal.Text = GetOffWorkCountdown(cfg);

        if (friVal != null) friVal.Text = GetFridayDays();
        if (payVal != null) payVal.Text = GetPaydayDays(cfg);
        if (earnVal != null) earnVal.Text = GetEarned(cfg).ToString("N2");
    }

    // ---- 与旧版 Get-ClockXxx 对齐的计算（纯数字） ----
    private static string GetOffWorkCountdown(ClockConfig cfg)
    {
        var now = DateTime.Now;
        if (!IsWorkDay(cfg)) return "00:00:00";
        var end = ParseTodayTime(cfg.workEnd);
        if (now >= end) return "00:00:00";
        var ts = end - now;
        return $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private static bool IsWorkDay(ClockConfig cfg)
    {
        var dayName = DateTime.Now.DayOfWeek switch
        {
            DayOfWeek.Monday => "周一", DayOfWeek.Tuesday => "周二", DayOfWeek.Wednesday => "周三",
            DayOfWeek.Thursday => "周四", DayOfWeek.Friday => "周五", DayOfWeek.Saturday => "周六",
            _ => "周日"
        };
        return cfg.workDays.Contains(dayName);
    }

    private static DateTime ParseTodayTime(string hhmm)
    {
        if (TimeSpan.TryParse(hhmm, out var ts)) return DateTime.Today.Add(ts);
        return DateTime.Today;
    }

    private static string GetFridayDays()
    {
        var now = DateTime.Now;
        var diff = ((int)DayOfWeek.Friday - (int)now.DayOfWeek + 7) % 7;
        return diff.ToString();
    }

    private static string GetPaydayDays(ClockConfig cfg)
    {
        var now = DateTime.Now;
        var pay = Math.Clamp(cfg.payday, 1, 28);
        var daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
        var target = Math.Min(pay, daysInMonth);
        var thisMonth = new DateTime(now.Year, now.Month, target);
        if (now.Date <= thisMonth) return (thisMonth - now.Date).Days.ToString();
        var nextMonth = now.AddMonths(1);
        var dim = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
        var target2 = Math.Min(pay, dim);
        var next = new DateTime(nextMonth.Year, nextMonth.Month, target2);
        return (next - now.Date).Days.ToString();
    }

    private static double GetEarned(ClockConfig cfg)
    {
        var now = DateTime.Now;
        if (!IsWorkDay(cfg)) return 0.0;
        var start = ParseTodayTime(cfg.workStart);
        var end = ParseTodayTime(cfg.workEnd);
        var total = (end - start).TotalSeconds;
        if (total <= 0) return 0.0;
        if (now <= start) return 0.0;
        if (now >= end) return cfg.dailyIncome;
        return cfg.dailyIncome * (now - start).TotalSeconds / total;
    }

    /// <summary>关闭工作钟悬浮球（托盘可跨实例直接调用）。</summary>
    public static void StopClock()
    {
        try { timer?.Stop(); timer?.Dispose(); } catch { }
        timer = null;
        try { ballForm?.Close(); } catch { }
        try { cardForm?.Close(); } catch { }
        ballForm = null;
        cardForm = null;
    }

    // ================= 工具 =================
    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void SetRoundRegion(Form form, int diameter)
    {
        using var path = new GraphicsPath();
        path.AddEllipse(0, 0, diameter, diameter);
        form.Region = new Region(path);
    }

    /// <summary>给任意控件设置圆角矩形 Region。</summary>
    private static void SetControlRoundRegion(Control ctrl, int radius)
    {
        int w = ctrl.Width, h = ctrl.Height;
        if (w <= 0 || h <= 0) return;
        int r = Math.Min(radius, Math.Min(w, h) / 2);
        using var path = RoundedRect(new Rectangle(0, 0, w, h), r);
        ctrl.Region = new Region(path);
    }

    /// <summary>把颜色与目标色按比例混合，t∈[0,1] 为 target 的占比。</summary>
    private static Color Blend(Color c, Color target, float t)
    {
        int r = (int)(c.R + (target.R - c.R) * t);
        int g = (int)(c.G + (target.G - c.G) * t);
        int b = (int)(c.B + (target.B - c.B) * t);
        return Color.FromArgb(c.A, r, g, b);
    }

    private static Label MakeLabel(string text, Point loc) => new()
    {
        Text = text, Font = Theme.FontLbl, ForeColor = Theme.Sub, BackColor = Theme.Bg,
        Size = new Size(200, 18), Location = loc
    };

    private static string NameToHex(string name)
    {
        foreach (var c in ClockColors.All)
            if (c.Name == name) return c.Hex;
        return name.StartsWith("#") ? name : "#FFFFFF";
    }

    private static string HexToName(string hex)
    {
        foreach (var c in ClockColors.All)
            if (c.Hex.Equals(hex, StringComparison.OrdinalIgnoreCase)) return c.Name;
        return hex;
    }
}

/// <summary>常见颜色预设。</summary>
public static class ClockColors
{
    public record C(string Name, string Hex);

    public static readonly C[] All =
    {
        new("白色", "#FFFFFF"),
        new("黑色", "#0F172A"),
        new("深蓝", "#1E293B"),
        new("蓝色", "#3B82F6"),
        new("绿色", "#22C55E"),
        new("紫色", "#8B5CF6"),
        new("粉色", "#EC4899"),
        new("红色", "#EF4444"),
        new("琥珀", "#F59E0B"),
        new("暖橙", "#FFCD9B"),
    };

    public static string[] Names => All.Select(c => c.Name).ToArray();
}
