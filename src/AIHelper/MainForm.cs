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

        Text = Ui.AppTitle;
        Size = new Size(470, 710);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Theme.Bg;
        // 不置顶：让新打开的窗口（桌宠弹框等）能正常盖在上面，避免互相遮挡无法操作
        Font = new Font("微软雅黑", 10f);
        ForeColor = Theme.Text;
        // 运行时窗口图标：单文件发布下 ApplicationIcon 只影响 exe 文件图标，
        // 任务栏里"运行中窗口"的图标必须显式设置 Form.Icon 才会生效。
        try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        // 各页面
        panelHome = BuildHomePanel();
        var panelTool = BuildToolPanel();
        var panelAiCfg = new AIConfigPage(this).Panel;
        var panelLife = BuildLifePanel();
        var panelCollect = new WeChatCollectPage(this).Panel;
        var panelImage = new ImageGenPage(this).Panel;

        panels["home"] = panelHome;
        panels["tool"] = panelTool;
        panels["ai"] = panelAiCfg;
        panels["life"] = panelLife;
        panels["collect"] = panelCollect;
        panels["image"] = panelImage;

        Controls.Add(panelHome);
        Controls.Add(panelTool);
        Controls.Add(panelAiCfg);
        Controls.Add(panelLife);
        Controls.Add(panelCollect);
        Controls.Add(panelImage);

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
        p.Controls.Add(Ui.Title("AI 助手", new Point(28, 28)));
        p.Controls.Add(Ui.Sub("桌面快捷工具 · 一键直达", new Point(28, 64)));

        var lblStatus = new Label
        {
            Text = "就绪", Font = Theme.FontSub, ForeColor = Theme.Sub,
            BackColor = Color.Transparent, Size = new Size(414, 26), Location = new Point(28, 420),
            TextAlign = ContentAlignment.MiddleLeft
        };
        p.Controls.Add(lblStatus);

        var btnFolder = Ui.Nav("AI 配置", Theme.Blue, new Point(28, 106), new Size(398, 56));
        btnFolder.Click += (s, e) => ShowPanel("ai");
        p.Controls.Add(btnFolder);

        var btnLife = Ui.Nav("生活", Theme.Green, new Point(28, 172), new Size(398, 56));
        btnLife.Click += (s, e) => ShowPanel("life");
        p.Controls.Add(btnLife);

        var btnTool = Ui.Nav("工具", Theme.Purple, new Point(28, 238), new Size(398, 56));
        btnTool.Click += (s, e) => ShowPanel("tool");
        p.Controls.Add(btnTool);

        var btnClose = Ui.Ghost("关闭页面", new Point(28, 314), new Size(398, 48));
        btnClose.ForeColor = Theme.Red;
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

        _toolListPanel.Controls.Add(Ui.Title("工具", new Point(28, 24)));
        _toolListPanel.Controls.Add(Ui.Sub("请选择要使用的工具", new Point(28, 60)));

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
            ("符号替换", Theme.Purple, new Point(28, 108)),
            ("JSON 格式化", Theme.Blue, new Point(236, 108)),
            ("中英标点", Theme.Green, new Point(28, 172)),
            ("时间戳转换", Theme.Amber, new Point(236, 172)),
            ("去除转义", Theme.Red, new Point(28, 236)),
            ("去重", Theme.Cyan, new Point(236, 236)),
        };

        foreach (var (text, accent, loc) in btns)
        {
            var b = Ui.Nav(text, accent, loc, new Size(190, 54));
            b.Font = Theme.FontBtnS;
            string key = text;
            b.Click += (s, e) => ShowTool(key);
            _toolListPanel.Controls.Add(b);
        }

        var btnBack = Ui.Ghost("返回", new Point(28, 380), new Size(398, 48));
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

        p.Controls.Add(Ui.Title("生活", new Point(28, 24)));
        p.Controls.Add(Ui.Sub("请选择生活功能", new Point(28, 60)));

        // 数据收集整理（微信）—— 已接入 Python 桥接 + DeepSeek 分析
        var btnCollect = Ui.Nav("数据收集整理", Theme.Green, new Point(28, 108), new Size(398, 54));
        btnCollect.Click += (s, e) => ShowPanel("collect");
        p.Controls.Add(btnCollect);

        // 工作钟
        var btnClock = Ui.Nav("工作钟", Theme.Amber, new Point(28, 172), new Size(398, 54));
        btnClock.Click += (s, e) =>
        {
            var clockPage = new ClockPage(this);
            clockPage.ShowConfig();
        };
        p.Controls.Add(btnClock);

        // 桌宠
        var btnPet = Ui.Nav("桌宠", Theme.Pink, new Point(28, 236), new Size(398, 54));
        btnPet.Click += (s, e) =>
        {
            var petPage = new PetPage(this);
            petPage.ShowEntry();
        };
        p.Controls.Add(btnPet);

        // 生图（文案 → 模板转换 → 生图）
        var btnImage = Ui.Nav("生图", Theme.Blue, new Point(28, 300), new Size(398, 54));
        btnImage.Click += (s, e) => ShowPanel("image");
        p.Controls.Add(btnImage);

        var btnFate = Ui.Nav("命理", Theme.Purple, new Point(28, 364), new Size(398, 54));
        btnFate.Click += (s, e) => FatePage.Open(this);
        p.Controls.Add(btnFate);

        var btnBack = Ui.Ghost("返回", new Point(28, 428), new Size(398, 48));
        btnBack.Click += (s, e) => ShowPanel("home");
        p.Controls.Add(btnBack);

        return p;
    }
}
