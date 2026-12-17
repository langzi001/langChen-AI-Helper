using System.Drawing;
using AIHelper.Common;
using AIHelper.Pages;
using AIHelper.Services;

namespace AIHelper;

public class MainForm : Form
{
    private readonly Panel panelHome;
    private readonly Dictionary<string, Panel> panels = new();

    public MainForm()
    {
        // 初始化路径 + 迁移旧配置
        AppPaths.EnsureDirs();
        AppPaths.MigrateLegacyConfigOnce();

        Text = "AI 助手面板";
        Size = new Size(470, 710);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Theme.Bg;
        // 不置顶：让新打开的窗口（桌宠弹框等）能正常盖在上面，避免互相遮挡无法操作
        Font = new Font("微软雅黑", 10f);
        // 运行时窗口图标：单文件发布下 ApplicationIcon 只影响 exe 文件图标，
        // 任务栏里"运行中窗口"的图标必须显式设置 Form.Icon 才会生效。
        try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        // 各页面
        panelHome = BuildHomePanel();
        var panelTool = BuildToolPanel();
        var panelAiCfg = new AIConfigPage(this).Panel;
        var panelLife = BuildLifePanel();
        var panelCollect = new WeChatCollectPage(this).Panel;

        panels["home"] = panelHome;
        panels["tool"] = panelTool;
        panels["ai"] = panelAiCfg;
        panels["life"] = panelLife;
        panels["collect"] = panelCollect;

        Controls.Add(panelHome);
        Controls.Add(panelTool);
        Controls.Add(panelAiCfg);
        Controls.Add(panelLife);
        Controls.Add(panelCollect);

        ShowPanel("home");
    }

    public void ShowPanel(string name)
    {
        foreach (var kv in panels) kv.Value.Visible = false;
        if (panels.ContainsKey(name)) panels[name].Visible = true;
    }

    // ================= 主页 =================
    private Panel BuildHomePanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };

        var lblTitle = new Label
        {
            Text = "AI 助手面板", Font = Theme.FontTitle, ForeColor = Theme.White,
            BackColor = Theme.Bg, Size = new Size(430, 46), Location = new Point(20, 24),
            TextAlign = ContentAlignment.MiddleCenter
        };
        p.Controls.Add(lblTitle);

        var lblSub = new Label
        {
            Text = "桌面快捷工具 · 一键直达", Font = Theme.FontSub, ForeColor = Theme.Sub,
            BackColor = Theme.Bg, Size = new Size(430, 26), Location = new Point(20, 70),
            TextAlign = ContentAlignment.MiddleCenter
        };
        p.Controls.Add(lblSub);

        var lblStatus = new Label
        {
            Text = "就绪", Font = Theme.FontSub, ForeColor = Theme.Sub,
            BackColor = Theme.Bg, Size = new Size(430, 26), Location = new Point(20, 408),
            TextAlign = ContentAlignment.MiddleCenter
        };
        p.Controls.Add(lblStatus);

        // AI 配置
        var btnFolder = MakeButton("AI 配置", Theme.Blue, Theme.BlueH, new Point(45, 106));
        btnFolder.Click += (s, e) => ShowPanel("ai");
        p.Controls.Add(btnFolder);

        // 生活
        var btnLife = MakeButton("生活", Theme.Green, Theme.GreenH, new Point(45, 178));
        btnLife.Click += (s, e) => ShowPanel("life");
        p.Controls.Add(btnLife);

        // 工具
        var btnTool = MakeButton("工具", Theme.Purple, Theme.PurpleH, new Point(45, 250));
        btnTool.Click += (s, e) => ShowPanel("tool");
        p.Controls.Add(btnTool);

        // 关闭
        var btnClose = MakeButton("关闭页面", Theme.Red, Theme.RedH, new Point(45, 322));
        btnClose.Click += (s, e) => Close();
        p.Controls.Add(btnClose);

        return p;
    }

    // ================= 工具列表 =================
    private Panel _toolListPanel = null!;
    private Dictionary<string, Panel> _toolPages = new();

    private Panel BuildToolPanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        // 工具列表子面板（标题 + 6 按钮 + 返回），单独一层，便于返回时切换
        _toolListPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        p.Controls.Add(_toolListPanel);

        var lblTitle = new Label
        {
            Text = "工具", Font = Theme.FontTitle, ForeColor = Theme.White,
            BackColor = Theme.Bg, Size = new Size(430, 46), Location = new Point(20, 24),
            TextAlign = ContentAlignment.MiddleCenter
        };
        _toolListPanel.Controls.Add(lblTitle);

        var lblSub = new Label
        {
            Text = "请选择要使用的工具", Font = Theme.FontSub, ForeColor = Theme.Sub,
            BackColor = Theme.Bg, Size = new Size(430, 26), Location = new Point(20, 74),
            TextAlign = ContentAlignment.MiddleCenter
        };
        _toolListPanel.Controls.Add(lblSub);

        // 工具页面（先挂上 6 个工具页，按钮点击切换）
        _toolPages = new Dictionary<string, Panel>
        {
            ["符号替换"] = new SymbolReplacePage(this).Panel,
            ["JSON 格式化"] = new JsonFormatPage(this).Panel,
            ["中英标点"] = new PunctuationPage(this).Panel,
            ["时间戳转换"] = new TimestampPage(this).Panel,
            ["去除转义"] = new UnescapePage(this).Panel,
            ["去重"] = new DedupPage(this).Panel,
        };
        foreach (var tp in _toolPages.Values)
        {
            tp.Visible = false;
            p.Controls.Add(tp);
        }

        // 6 个按钮（2 列）
        var btns = new[]
        {
            ("符号替换", Theme.Purple, Theme.PurpleH, new Point(25, 120)),
            ("JSON 格式化", Theme.Blue, Theme.BlueH, new Point(235, 120)),
            ("中英标点", Theme.Green, Theme.GreenH, new Point(25, 182)),
            ("时间戳转换", Theme.Amber, Theme.AmberH, new Point(235, 182)),
            ("去除转义", Theme.Red, Theme.RedH, new Point(25, 244)),
            ("去重", Theme.Cyan, Theme.CyanH, new Point(235, 244)),
        };

        foreach (var (text, c, ch, loc) in btns)
        {
            var b = new Button
            {
                Text = text, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Theme.White,
                Font = Theme.FontBtnS, Size = new Size(200, 52), Location = loc, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.MouseEnter += (s, e) => b.BackColor = ch;
            b.MouseLeave += (s, e) => b.BackColor = c;
            string key = text;
            b.Click += (s, e) => ShowTool(key);
            _toolListPanel.Controls.Add(b);
        }

        var btnBack = MakeButton("返回", Theme.Gray, Theme.GrayH, new Point(45, 380), new Size(380, 52));
        btnBack.Click += (s, e) => ShowPanel("home");
        _toolListPanel.Controls.Add(btnBack);

        return p;
    }

    /// <summary>显示工具列表。</summary>
    public void ShowToolList()
    {
        ShowPanel("tool");
        if (_toolListPanel != null) _toolListPanel.Visible = true;
        foreach (var tp in _toolPages.Values) tp.Visible = false;
    }

    /// <summary>显示某个工具页。</summary>
    private void ShowTool(string key)
    {
        if (_toolListPanel != null) _toolListPanel.Visible = false;
        foreach (var tp in _toolPages.Values) tp.Visible = false;
        if (_toolPages.ContainsKey(key)) _toolPages[key].Visible = true;
    }

    // ================= 生活板块 =================
    private Panel BuildLifePanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        var lblTitle = new Label
        {
            Text = "生活", Font = Theme.FontTitle, ForeColor = Theme.White,
            BackColor = Theme.Bg, Size = new Size(430, 46), Location = new Point(20, 24),
            TextAlign = ContentAlignment.MiddleCenter
        };
        p.Controls.Add(lblTitle);

        var lblSub = new Label
        {
            Text = "请选择生活功能", Font = Theme.FontSub, ForeColor = Theme.Sub,
            BackColor = Theme.Bg, Size = new Size(430, 26), Location = new Point(20, 74),
            TextAlign = ContentAlignment.MiddleCenter
        };
        p.Controls.Add(lblSub);

        // 数据收集整理（微信）—— 已接入 Python 桥接 + DeepSeek 分析
        var btnCollect = MakeButton("数据收集整理", Theme.Green, Theme.GreenH, new Point(45, 120));
        btnCollect.Click += (s, e) => ShowPanel("collect");
        p.Controls.Add(btnCollect);

        // 工作钟
        var btnClock = MakeButton("工作钟", Theme.Amber, Theme.AmberH, new Point(45, 192));
        btnClock.Click += (s, e) =>
        {
            var clockPage = new ClockPage(this);
            clockPage.ShowConfig();
        };
        p.Controls.Add(btnClock);

        // 桌宠
        var btnPet = MakeButton("桌宠", Theme.Pink, Theme.PinkH, new Point(45, 264));
        btnPet.Click += (s, e) =>
        {
            var petPage = new PetPage(this);
            petPage.ShowEntry();
        };
        p.Controls.Add(btnPet);

        var btnBack = MakeButton("返回", Theme.Gray, Theme.GrayH, new Point(45, 380), new Size(380, 52));
        btnBack.Click += (s, e) => ShowPanel("home");
        p.Controls.Add(btnBack);

        return p;
    }

    // ================= 通用按钮工厂 =================
    private Button MakeButton(string text, Color c, Color ch, Point loc, Size? size = null)
    {
        var b = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Theme.White,
            Font = Theme.FontBtn, Size = size ?? new Size(380, 62), Location = loc, Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.MouseEnter += (s, e) => b.BackColor = ch;
        b.MouseLeave += (s, e) => b.BackColor = c;
        return b;
    }
}
