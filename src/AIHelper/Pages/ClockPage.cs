using System.Drawing;
using AIHelper.Common;
using AIHelper.Pet;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>工作钟：配置页 + 悬浮球/卡片弹框。</summary>
public class ClockPage
{
    private readonly MainForm host;

    // 配置页控件
    private readonly Panel panelConfig;
    private readonly Dictionary<string, UiChip> dayChecks = new();
    private UiTimePicker dtStart = null!;
    private UiTimePicker dtEnd = null!;
    private UiTimePicker dtLunchStart = null!;
    private UiTimePicker dtLunchEnd = null!;
    private ComboBox cmbFontColor = null!;
    private ComboBox cmbBgColor = null!;
    private TextBox txtPayday = null!;
    private TextBox txtIncome = null!;
    private Label lblTip = null!;

    // 悬浮球 + 卡片（static：托盘可跨页面实例控制同一份工作钟）
    private static Form? ballForm;
    private static ClockCardForm? cardForm;
    private static ClockDetailForm? detailForm;
    private static bool detailOpen;
    private static ClockConfig? runningCfg;
    private static Point ballDownScreen;
    private static bool ballDragged;
    private static System.Windows.Forms.Timer? timer;

    /// <summary>工作钟是否正在运行（悬浮球存在且未销毁）。</summary>
    public static bool IsRunning => ballForm != null && !ballForm.IsDisposed;

    internal Panel ConfigPanel => panelConfig;

    public ClockPage(MainForm host)
    {
        this.host = host;
        panelConfig = BuildConfigPanel();

        dtStart = (UiTimePicker)panelConfig.Controls.Find("dtStart", true)[0];
        dtEnd = (UiTimePicker)panelConfig.Controls.Find("dtEnd", true)[0];
        dtLunchStart = (UiTimePicker)panelConfig.Controls.Find("dtLunchStart", true)[0];
        dtLunchEnd = (UiTimePicker)panelConfig.Controls.Find("dtLunchEnd", true)[0];
        cmbFontColor = (ComboBox)panelConfig.Controls.Find("cmbFontColor", true)[0];
        cmbBgColor = (ComboBox)panelConfig.Controls.Find("cmbBgColor", true)[0];
        txtPayday = (TextBox)panelConfig.Controls.Find("txtPayday", true)[0];
        txtIncome = (TextBox)panelConfig.Controls.Find("txtIncome", true)[0];
        lblTip = (Label)panelConfig.Controls.Find("lblTip", true)[0];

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
            Text = "工作钟配置", Size = new Size(470, 700),
        };
        Ui.StyleDialog(dlg);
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

        p.Controls.Add(Ui.Title("工作钟配置", new Point(20, 10)));
        p.Controls.Add(Ui.Sub("上下班、午休、发薪日与悬浮球颜色", new Point(20, 42)));

        // 排班：工作日胶囊 + 上下班 / 午休
        var card = Ui.Card(new Point(20, 68), new Size(414, 224));
        card.Controls.Add(Ui.Label("工作日", new Point(12, 10), 80));

        var btnWeekdays = Ui.Button("一至五", Theme.Input, Theme.SurfaceHover, new Point(242, 8), new Size(72, 26), Theme.FontBtnS);
        btnWeekdays.Click += (_, _) => SetWorkDays("周一", "周二", "周三", "周四", "周五");
        card.Controls.Add(btnWeekdays);
        var btnAll = Ui.Button("全周", Theme.Input, Theme.SurfaceHover, new Point(322, 8), new Size(72, 26), Theme.FontBtnS);
        btnAll.Click += (_, _) => SetWorkDays("周一", "周二", "周三", "周四", "周五", "周六", "周日");
        card.Controls.Add(btnAll);

        string[] days = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
        string[] shortDays = { "一", "二", "三", "四", "五", "六", "日" };
        const int chipW = 50, chipH = 32, chipGap = 6, chipX0 = 12, chipY = 42;
        for (int i = 0; i < days.Length; i++)
        {
            var chip = Ui.Chip(shortDays[i], new Point(chipX0 + i * (chipW + chipGap), chipY), new Size(chipW, chipH));
            chip.Name = "day_" + days[i];
            dayChecks[days[i]] = chip;
            card.Controls.Add(chip);
        }

        card.Controls.Add(Ui.Label("上班时间", new Point(12, 84), 180));
        dtStart = Ui.TimePicker(new Point(12, 104), new Size(186, 38));
        dtStart.Name = "dtStart";
        dtStart.Value = DateTime.Today.AddHours(9);
        card.Controls.Add(dtStart);

        card.Controls.Add(Ui.Label("下班时间", new Point(216, 84), 180));
        dtEnd = Ui.TimePicker(new Point(216, 104), new Size(186, 38));
        dtEnd.Name = "dtEnd";
        dtEnd.Value = DateTime.Today.AddHours(18);
        card.Controls.Add(dtEnd);

        card.Controls.Add(Ui.Label("午休开始", new Point(12, 148), 180));
        dtLunchStart = Ui.TimePicker(new Point(12, 168), new Size(186, 38));
        dtLunchStart.Name = "dtLunchStart";
        dtLunchStart.Value = DateTime.Today.AddHours(12);
        card.Controls.Add(dtLunchStart);

        card.Controls.Add(Ui.Label("午休结束", new Point(216, 148), 180));
        dtLunchEnd = Ui.TimePicker(new Point(216, 168), new Size(186, 38));
        dtLunchEnd.Name = "dtLunchEnd";
        dtLunchEnd.Value = DateTime.Today.AddHours(13);
        card.Controls.Add(dtLunchEnd);
        p.Controls.Add(card);

        // 颜色
        p.Controls.Add(MakeLabel("字体颜色", new Point(20, 308)));
        cmbFontColor = Ui.Combo(new Point(20, 326), new Size(190, 26));
        cmbFontColor.Name = "cmbFontColor";
        cmbFontColor.Items.AddRange(ClockColors.Names);
        p.Controls.Add(cmbFontColor);

        p.Controls.Add(MakeLabel("背景颜色", new Point(244, 308)));
        cmbBgColor = Ui.Combo(new Point(244, 326), new Size(190, 26));
        cmbBgColor.Name = "cmbBgColor";
        cmbBgColor.Items.AddRange(ClockColors.Names);
        p.Controls.Add(cmbBgColor);

        // 发薪日 + 每日收入
        p.Controls.Add(MakeLabel("发薪日（1-31）", new Point(20, 370)));
        txtPayday = Ui.Input(new Point(20, 388), new Size(190, 26));
        txtPayday.Name = "txtPayday";
        p.Controls.Add(txtPayday);

        p.Controls.Add(MakeLabel("每日收入（元）", new Point(244, 370)));
        txtIncome = Ui.Input(new Point(244, 388), new Size(190, 26));
        txtIncome.Name = "txtIncome";
        p.Controls.Add(txtIncome);

        // 开启工作钟按钮
        var btnStart = Ui.Button("保存并开启工作钟", Theme.Green, Theme.GreenH, new Point(20, 436), new Size(414, 44));
        btnStart.Click += (s, e) => { if (SaveConfig()) StartClock(); };
        p.Controls.Add(btnStart);

        lblTip = Ui.Tip(new Point(20, 486), 414);
        lblTip.Name = "lblTip";
        lblTip.Size = new Size(414, 24);
        p.Controls.Add(lblTip);

        var btnClose = Ui.Ghost("关闭", new Point(20, 514), new Size(414, 44));
        btnClose.Click += (s, e) => { panelConfig.FindForm()?.Close(); };
        p.Controls.Add(btnClose);

        return p;
    }

    private void SetWorkDays(params string[] days)
    {
        var set = new HashSet<string>(days);
        foreach (var kv in dayChecks)
            kv.Value.Checked = set.Contains(kv.Key);
    }

    private void LoadConfigForm()
    {
        var cfg = ConfigService.LoadClockConfig();
        if (cfg == null) return;

        foreach (var d in dayChecks.Keys) dayChecks[d].Checked = cfg.workDays.Contains(d);

        if (TimeSpan.TryParse(cfg.workStart, out var ts)) dtStart.Value = DateTime.Today.Add(ts);
        if (TimeSpan.TryParse(cfg.workEnd, out var te)) dtEnd.Value = DateTime.Today.Add(te);
        if (TimeSpan.TryParse(cfg.lunchStart, out var ls)) dtLunchStart.Value = DateTime.Today.Add(ls);
        if (TimeSpan.TryParse(cfg.lunchEnd, out var le)) dtLunchEnd.Value = DateTime.Today.Add(le);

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

        if (dtLunchEnd.Value.TimeOfDay < dtLunchStart.Value.TimeOfDay)
        { lblTip.Text = "午休结束需晚于开始；无需午休则两端设成同一时间"; return false; }

        var prev = ConfigService.LoadClockConfig();
        var cfg = new ClockConfig
        {
            workDays = workDays,
            workStart = dtStart.Value.ToString("HH:mm"),
            workEnd = dtEnd.Value.ToString("HH:mm"),
            lunchStart = dtLunchStart.Value.ToString("HH:mm"),
            lunchEnd = dtLunchEnd.Value.ToString("HH:mm"),
            fontColor = NameToHex(cmbFontColor.Text),
            bgColor = NameToHex(cmbBgColor.Text),
            payday = payday,
            dailyIncome = income,
            ballX = prev?.ballX ?? int.MinValue,
            ballY = prev?.ballY ?? int.MinValue,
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

        // 悬浮球：光滑 3D 球模型（体积光 + 边缘轮廓 + 高光 + 接触阴影），颜色仍取自配置 bgColor。
        // 用 per-pixel alpha 分层窗体（AlphaForm）承载：阴影与抗锯齿边缘干净透明，且永不抢焦点。
        var ballBase = Theme.FromHex(cfg.bgColor) ?? Theme.Amber;
        // 初始点：优先位置记忆（仍在某块物理屏可见），否则目标屏（左邻副屏优先）右下角
        Point ballLocation;
        if (cfg.ballX != int.MinValue && ScreenHelper.IsVisiblePosition(new Point(cfg.ballX, cfg.ballY), 52, 52))
            ballLocation = new Point(cfg.ballX, cfg.ballY);
        else
            ballLocation = ScreenHelper.GetSpawnPoint(52, 52, 8, 28);   // 等价旧式 Right-60 / Bottom-80
        ballForm = new ClockBallForm(ballBase)
        {
            Location = ballLocation
        };
        runningCfg = cfg;
        detailOpen = false;
        ballForm.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) OnBallDragStart(); };
        ballForm.MouseMove += (s, e) => OnBallDragMove(e);
        ballForm.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) OnBallMouseUp(); };
        ballForm.MouseEnter += (s, e) => { if (!detailOpen) ShowCard(cfg); };
        ballForm.Show();
        // 显示器变化（副屏拔出/分辨率改变）导致球越界时，自动搬回目标屏初始点
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnClockDisplaySettingsChanged;

        // 卡片：GDI+ 塑料面板 + 三块凸起玻璃瓷片（体积光/高光/接触阴影），不再用扁平 Panel 盒子。
        var cardBg = Theme.FromHex(cfg.bgColor) ?? Theme.Bg;
        var cardFg = Theme.FromHex(cfg.fontColor) ?? Theme.White;
        ClockCardRenderer.DerivePalette(cardBg, cardFg, out var boxColor, out var labelColor, out var valueColor);
        cardForm = new ClockCardForm(cardBg, cardFg, boxColor, labelColor, valueColor);
        detailForm = new ClockDetailForm(cardBg, cardFg, boxColor, labelColor, valueColor);

        timer = new System.Windows.Forms.Timer { Interval = 200 };
        timer.Tick += (s, e) =>
        {
            if (ballForm == null || ballForm.IsDisposed) { StopClock(); return; }
            var live = runningCfg ?? cfg;
            if (detailOpen)
            {
                if (!IsMouseOverBall() && !IsMouseOverDetail()) HideDetail();
                else
                {
                    UpdateDetailDisplay(live);
                    PositionDetail();
                }
                return;
            }
            if (!IsMouseOverBall() && cardForm != null && cardForm.Visible)
                cardForm.Visible = false;
            if (cardForm != null && cardForm.Visible)
            {
                UpdateCardDisplay(live);
                PositionCard();
            }
        };
        timer.Start();
    }

    private static Point ballDragOffset = Point.Empty;

    private static void OnBallDragStart()
    {
        ballDownScreen = Cursor.Position;
        ballDragged = false;
        ballDragOffset = new Point(Cursor.Position.X - ballForm!.Left, Cursor.Position.Y - ballForm.Top);
    }

    private static void OnBallDragMove(MouseEventArgs e)
    {
        if (ballForm == null || e.Button != MouseButtons.Left) return;
        if (!ballDragged)
        {
            int dx = Cursor.Position.X - ballDownScreen.X;
            int dy = Cursor.Position.Y - ballDownScreen.Y;
            if (dx * dx + dy * dy > 25) ballDragged = true;
            else return;
        }
        ballForm.Location = new Point(Cursor.Position.X - ballDragOffset.X, Cursor.Position.Y - ballDragOffset.Y);
        (ballForm as AlphaForm)?.Submit();
        if (detailOpen) PositionDetail();
        else if (cardForm != null && cardForm.Visible) PositionCard();
    }

    private static void OnBallMouseUp()
    {
        if (ballDragged) SaveBallPosition();
        else ToggleDetail();
    }

    private static void ToggleDetail()
    {
        if (runningCfg == null) return;
        if (detailOpen) HideDetail(showHoverIfOverBall: true);
        else ShowDetail(runningCfg);
    }

    private static void ShowDetail(ClockConfig cfg)
    {
        if (detailForm == null || detailForm.IsDisposed) return;
        if (cardForm != null) cardForm.Visible = false;
        detailOpen = true;
        UpdateDetailDisplay(cfg);
        PositionDetail();
        detailForm.Show();
        detailForm.Render();
        ballForm?.BringToFront();
    }

    private static void HideDetail(bool showHoverIfOverBall = false)
    {
        detailOpen = false;
        if (detailForm != null && !detailForm.IsDisposed) detailForm.Visible = false;
        if (showHoverIfOverBall && IsMouseOverBall() && runningCfg != null)
            ShowCard(runningCfg);
    }

    /// <summary>把悬浮球位置写入工作钟配置（拖动结束 / 断屏搬回后调用，实现位置记忆）。</summary>
    private static void SaveBallPosition()
    {
        try
        {
            if (ballForm == null || ballForm.IsDisposed) return;
            var cfg = ConfigService.LoadClockConfig();
            if (cfg == null) return;
            cfg.ballX = ballForm.Left;
            cfg.ballY = ballForm.Top;
            ConfigService.SaveClockConfig(cfg);
        }
        catch { /* 记忆失败不影响主流程 */ }
    }

    private static void OnClockDisplaySettingsChanged(object? sender, EventArgs e)
    {
        // SystemEvents 回调在非 UI 线程，需 marshal 回 UI 线程再操作窗体
        var ball = ballForm;
        if (ball == null || ball.IsDisposed || !ball.IsHandleCreated) return;
        try
        {
            ball.BeginInvoke(new Action(() =>
            {
                if (ballForm == null || ballForm.IsDisposed) return;
                if (!ScreenHelper.IsVisiblePosition(ballForm.Location, ballForm.Width, ballForm.Height))
                {
                    ballForm.Location = ScreenHelper.GetSpawnPoint(ballForm.Width, ballForm.Height, 8, 28);
                    (ballForm as AlphaForm)?.Submit();
                    SaveBallPosition();
                    if (detailOpen) PositionDetail();
                    else if (cardForm != null && cardForm.Visible) PositionCard();
                }
            }));
        }
        catch { /* 窗体已销毁时忽略 */ }
    }

    private static void ShowCard(ClockConfig cfg)
    {
        if (detailOpen) return;
        if (cardForm == null || cardForm.IsDisposed) return;
        UpdateCardDisplay(cfg);
        PositionCard();
        cardForm.Show();
        cardForm.Render();
        ballForm?.BringToFront();
    }

    private static void PositionCard()
    {
        if (ballForm == null || cardForm == null) return;
        var screen = Screen.FromControl(ballForm).WorkingArea;   // 按球所在屏夹取（副屏上卡片不再被拉回主屏）
        // 卡片在球的正上方（可偏上，不一定是正上方），与球水平居中
        int x = ballForm.Left + (ballForm.Width - cardForm.Width) / 2;
        // 越界则贴边
        if (x < screen.Left) x = screen.Left;
        if (x + cardForm.Width > screen.Right) x = screen.Right - cardForm.Width;
        // 上方放不下则放到球下方
        int y = ballForm.Top - cardForm.Height - 8;
        if (y < screen.Top) y = ballForm.Bottom + 8;
        if (y + cardForm.Height > screen.Bottom) y = screen.Bottom - cardForm.Height;
        var loc = new Point(x, y);
        if (cardForm.Location == loc) return;
        cardForm.Location = loc;
        cardForm.Submit();
    }

    private static bool IsMouseOverBall()
    {
        if (ballForm == null || ballForm.IsDisposed) return false;
        var r = ballForm.Bounds;
        r.Inflate(6, 6);
        return r.Contains(Cursor.Position);
    }

    private static bool IsMouseOverDetail()
    {
        if (detailForm == null || detailForm.IsDisposed || !detailForm.Visible) return false;
        var r = detailForm.Bounds;
        r.Inflate(14, 14);
        return r.Contains(Cursor.Position);
    }

    private static ClockCardRenderer.Snapshot ToRenderSnap(ClockConfig cfg, Color bg, Color fg, Color box, Color label, Color value)
    {
        var s = ClockService.Compute(cfg);
        return new ClockCardRenderer.Snapshot(
            bg, fg, box, label, value,
            s.Caption, s.TimeText, s.Progress,
            s.RestDays, s.PaydayDays, s.TodayEarned, s.WeekEarned, s.MonthEarned);
    }

    private static void UpdateCardDisplay(ClockConfig cfg)
    {
        if (cardForm == null || cardForm.IsDisposed) return;
        cardForm.SetSnapshot(ToRenderSnap(cfg, cardForm.Bg, cardForm.Fg, cardForm.Box, cardForm.LabelColor, cardForm.ValueColor));
    }

    private static void UpdateDetailDisplay(ClockConfig cfg)
    {
        if (detailForm == null || detailForm.IsDisposed) return;
        detailForm.SetSnapshot(ToRenderSnap(cfg, detailForm.Bg, detailForm.Fg, detailForm.Box, detailForm.LabelColor, detailForm.ValueColor));
    }

    private static void PositionDetail()
    {
        if (ballForm == null || detailForm == null) return;
        var screen = Screen.FromControl(ballForm).WorkingArea;
        int x = ballForm.Left + (ballForm.Width - detailForm.Width) / 2;
        if (x < screen.Left) x = screen.Left;
        if (x + detailForm.Width > screen.Right) x = screen.Right - detailForm.Width;
        int y = ballForm.Top - detailForm.Height - 8;
        if (y < screen.Top) y = ballForm.Bottom + 8;
        if (y + detailForm.Height > screen.Bottom) y = screen.Bottom - detailForm.Height;
        var loc = new Point(x, y);
        if (detailForm.Location == loc) return;
        detailForm.Location = loc;
        detailForm.Submit();
    }

    /// <summary>关闭工作钟悬浮球（托盘可跨实例直接调用）。</summary>
    public static void StopClock()
    {
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnClockDisplaySettingsChanged;
        try { timer?.Stop(); timer?.Dispose(); } catch { }
        timer = null;
        detailOpen = false;
        runningCfg = null;
        try { ballForm?.Close(); } catch { }
        try { cardForm?.Close(); } catch { }
        try { detailForm?.Close(); } catch { }
        ballForm = null;
        cardForm = null;
        detailForm = null;
    }

    /// <summary>
    /// 工作钟悬浮球：光滑 3D 球（BallRenderer，体积光+边缘轮廓+高光+接触阴影），
    /// per-pixel alpha 分层窗体，颜色来自配置 bgColor。
    /// 窗体 52x52：球心 (26,23)、半径 21（球直径 42，与旧版 44 视觉接近），下方留出接触阴影空间。
    /// </summary>
    private sealed class ClockBallForm : AlphaForm
    {
        private readonly Color color;

        public ClockBallForm(Color color)
        {
            this.color = color;
            Size = new Size(52, 52);
        }

        public override void Render()
        {
            if (Width <= 0 || Height <= 0) return;
            RenderFrame(g => new BallRenderer(g).Draw(26f, 23f, 21f, color));
        }
    }

    /// <summary>
    /// 工作钟悬停卡片：ClockCardRenderer 绘制的塑料面板，分层窗体承载阴影与抗锯齿圆角。
    /// </summary>
    private sealed class ClockCardForm : AlphaForm
    {
        public Color Bg { get; }
        public Color Fg { get; }
        public Color Box { get; }
        public Color LabelColor { get; }
        public Color ValueColor { get; }
        private ClockCardRenderer.Snapshot snap;

        public ClockCardForm(Color bg, Color fg, Color box, Color label, Color value)
        {
            Bg = bg; Fg = fg; Box = box; LabelColor = label; ValueColor = value;
            snap = new ClockCardRenderer.Snapshot(bg, fg, box, label, value,
                "距离下班还有", "--:--:--", 0f, "-", "-", "-", "-", "-");
            Size = new Size(ClockCardRenderer.Width, ClockCardRenderer.Height);
        }

        public void SetSnapshot(ClockCardRenderer.Snapshot next)
        {
            if (snap.Equals(next)) return;
            snap = next;
            if (IsHandleCreated) Render();
        }

        public override void Render()
        {
            if (Width <= 0 || Height <= 0) return;
            var copy = snap;
            RenderFrame(g => new ClockCardRenderer(g).Draw(copy));
        }
    }

    private sealed class ClockDetailForm : AlphaForm
    {
        public Color Bg { get; }
        public Color Fg { get; }
        public Color Box { get; }
        public Color LabelColor { get; }
        public Color ValueColor { get; }
        private ClockCardRenderer.Snapshot snap;

        public ClockDetailForm(Color bg, Color fg, Color box, Color label, Color value)
        {
            Bg = bg; Fg = fg; Box = box; LabelColor = label; ValueColor = value;
            snap = new ClockCardRenderer.Snapshot(bg, fg, box, label, value,
                "距离下班还有", "--:--:--", 0f, "-", "-", "-", "-", "-");
            Size = new Size(ClockCardRenderer.DetailWidth, ClockCardRenderer.DetailHeight);
        }

        public void SetSnapshot(ClockCardRenderer.Snapshot next)
        {
            if (snap.Equals(next)) return;
            snap = next;
            if (IsHandleCreated) Render();
        }

        public override void Render()
        {
            if (Width <= 0 || Height <= 0) return;
            var copy = snap;
            RenderFrame(g => new ClockCardRenderer(g).DrawDetail(copy));
        }
    }

    // ================= 工具 =================

    private static Label MakeLabel(string text, Point loc) => Ui.Label(text, loc, 200);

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
