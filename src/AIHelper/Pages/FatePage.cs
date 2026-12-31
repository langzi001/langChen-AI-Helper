using System.Drawing;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>
/// 命理：独立弹框（略宽于主窗、不滚动）。四柱在上，命理图为小预览；生成后复制剪贴板，点击放大。
/// </summary>
public class FatePage
{
    private readonly MainForm host;
    public Panel Panel { get; }

    private readonly ComboBox cmbConfig;
    private readonly ComboBox cmbGender;
    private readonly TextBox txtYear;
    private readonly TextBox txtYearPillar;
    private readonly TextBox txtMonthPillar;
    private readonly TextBox txtDayPillar;
    private readonly TextBox txtHourPillar;
    private readonly TextBox txtStartAge;
    private readonly TextBox txtFirstDaYun;
    private readonly Button btnGenerate;
    private readonly Label lblStatus;
    private readonly PictureBox picPoster;

    private Bitmap? _chart;
    private Bitmap? _poster;
    private FateReport? _report;
    private bool _busy;
    private bool _disposed;

    public static void Open(MainForm host)
    {
        var page = new FatePage(host);
        var dlg = new Form { Size = new Size(540, 750) };
        Ui.StyleDialog(dlg);
        dlg.Size = new Size(540, 750);
        page.Panel.Visible = true;
        page.Panel.Dock = DockStyle.Fill;
        page.Panel.AutoScroll = false;
        dlg.Controls.Add(page.Panel);
        dlg.FormClosed += (_, _) => page.DisposeUi();
        Ui.ShowChild(host, dlg);
    }

    public FatePage(MainForm host)
    {
        this.host = host;
        Panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false, AutoScroll = false };

        const int x = 20, w = 484, col = 232, col2 = 272;
        Panel.Controls.Add(Ui.Title("命理", new Point(x, 10), w));
        Panel.Controls.Add(Ui.Sub("输入四柱 · 生成人生 K 线与命理图", new Point(x, 44), w));

        Panel.Controls.Add(Ui.Label("AI 配置", new Point(x, 76), 72));
        cmbConfig = Ui.Combo(new Point(x + 80, 70), new Size(w - 80, 26), listOnly: true);
        Panel.Controls.Add(cmbConfig);

        Panel.Controls.Add(Ui.Label("性别", new Point(x, 110), col));
        cmbGender = Ui.Combo(new Point(x, 128), new Size(col, 26), listOnly: true);
        cmbGender.Items.AddRange(new object[] { "男", "女" });
        cmbGender.SelectedIndex = 0;
        Panel.Controls.Add(cmbGender);

        Panel.Controls.Add(Ui.Label("出生年（阳历）", new Point(col2, 110), col));
        txtYear = Ui.Input(new Point(col2, 128), new Size(col, 26));
        txtYear.PlaceholderText = "如 1990";
        Panel.Controls.Add(txtYear);

        Panel.Controls.Add(Ui.Label("年柱", new Point(x, 168), col));
        txtYearPillar = Ui.Input(new Point(x, 186), new Size(col, 26));
        txtYearPillar.PlaceholderText = "如 庚午";
        Panel.Controls.Add(txtYearPillar);

        Panel.Controls.Add(Ui.Label("月柱", new Point(col2, 168), col));
        txtMonthPillar = Ui.Input(new Point(col2, 186), new Size(col, 26));
        txtMonthPillar.PlaceholderText = "如 戊寅";
        Panel.Controls.Add(txtMonthPillar);

        Panel.Controls.Add(Ui.Label("日柱", new Point(x, 226), col));
        txtDayPillar = Ui.Input(new Point(x, 244), new Size(col, 26));
        txtDayPillar.PlaceholderText = "如 丁丑";
        Panel.Controls.Add(txtDayPillar);

        Panel.Controls.Add(Ui.Label("时柱", new Point(col2, 226), col));
        txtHourPillar = Ui.Input(new Point(col2, 244), new Size(col, 26));
        txtHourPillar.PlaceholderText = "如 甲辰";
        Panel.Controls.Add(txtHourPillar);

        Panel.Controls.Add(Ui.Label("起运年龄（虚岁）", new Point(x, 284), col));
        txtStartAge = Ui.Input(new Point(x, 302), new Size(col, 26));
        txtStartAge.PlaceholderText = "如 5";
        Panel.Controls.Add(txtStartAge);

        Panel.Controls.Add(Ui.Label("第一步大运", new Point(col2, 284), col));
        txtFirstDaYun = Ui.Input(new Point(col2, 302), new Size(col, 26));
        txtFirstDaYun.PlaceholderText = "如 己卯";
        Panel.Controls.Add(txtFirstDaYun);

        btnGenerate = Ui.Button("生成命理", Theme.Green, Theme.GreenH, new Point(x, 344), new Size(w, 44));
        btnGenerate.Click += (s, e) => OnGenerate();
        Panel.Controls.Add(btnGenerate);

        lblStatus = new Label
        {
            Text = "填写四柱后生成；约 10–60 秒。生成后命理图会复制到剪贴板。",
            Font = Theme.FontTip, ForeColor = Theme.Sub,
            BackColor = Color.Transparent, Size = new Size(w, 20), Location = new Point(x, 394),
            TextAlign = ContentAlignment.MiddleLeft
        };
        Panel.Controls.Add(lblStatus);
        Panel.Controls.Add(new Label
        {
            Text = "仅供娱乐，理性看待，勿迷信",
            Font = Theme.FontTip, ForeColor = Theme.Sub,
            BackColor = Color.Transparent, Size = new Size(w, 18), Location = new Point(x, 414)
        });

        Panel.Controls.Add(Ui.Label("命理图（生成后自动复制；点击放大）", new Point(x, 434), w));
        const int tw = 220, th = 196;
        picPoster = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Theme.Input,
            Size = new Size(tw, th),
            Location = new Point(x + (w - tw) / 2, 454),
            Cursor = Cursors.Hand
        };
        picPoster.Click += (s, e) => ShowPosterZoom();
        Panel.Controls.Add(picPoster);

        var btnClose = Ui.Ghost("返回", new Point(x, 662), new Size(w, 42));
        btnClose.Click += (s, e) => Panel.FindForm()?.Close();
        Panel.Controls.Add(btnClose);

        Panel.VisibleChanged += (s, e) => { if (Panel.Visible) RefreshConfigs(); };
        Panel.Disposed += (s, e) => DisposeUi();
        RefreshConfigs();
    }

    private void RefreshConfigs()
    {
        var root = ConfigService.LoadAiConfig();
        var prev = cmbConfig.Text;
        cmbConfig.Items.Clear();
        foreach (var c in root.configs) cmbConfig.Items.Add(c.name);
        if (cmbConfig.Items.Count == 0)
        {
            SetStatus("尚未配置 AI：请先到「AI 配置」添加");
            return;
        }
        var def = root.configs.FirstOrDefault(c => c.isDefault)?.name;
        var pick = root.configs.Any(c => c.name == prev) ? prev : (def ?? root.configs[0].name);
        cmbConfig.Text = pick;
    }

    private (string name, string baseUrl, string key, string chatModel)? GetSelectedConfig()
    {
        var name = cmbConfig.Text;
        if (string.IsNullOrWhiteSpace(name)) return null;
        var root = ConfigService.LoadAiConfig();
        var item = root.configs.FirstOrDefault(c => c.name == name);
        if (item == null) return null;
        return (item.name, item.baseUrl, ConfigService.Decrypt(item.key) ?? "", item.model ?? "");
    }

    private FateInput? CollectInput()
    {
        var yearP = txtYearPillar.Text.Trim();
        if (yearP == "") return null;
        var monthP = txtMonthPillar.Text.Trim();
        var dayP = txtDayPillar.Text.Trim();
        var hourP = txtHourPillar.Text.Trim();
        if (monthP == "" || dayP == "" || hourP == "") return null;
        var year = txtYear.Text.Trim();
        if (year == "") return null;
        var start = txtStartAge.Text.Trim();
        var first = txtFirstDaYun.Text.Trim();
        if (start == "" || first == "") return null;
        return new FateInput
        {
            gender = cmbGender.Text.Trim() == "女" ? "女" : "男",
            birthYear = year,
            yearPillar = yearP,
            monthPillar = monthP,
            dayPillar = dayP,
            hourPillar = hourP,
            startAge = start,
            firstDaYun = first,
        };
    }

    private async void OnGenerate()
    {
        if (_busy) return;
        var cfg = GetSelectedConfig();
        if (cfg == null) { SetStatus("请先配置 AI"); return; }
        if (cfg.Value.key == "") { SetStatus("所选 AI 未设置 Key"); return; }
        var input = CollectInput();
        if (input == null) { SetStatus("请填写四柱、出生年、起运年龄与第一步大运"); return; }

        SetBusy(true);
        SetStatus("生成中，请稍候（约 10–60 秒）…");
        try
        {
            var r = await FateService.GenerateAsync(cfg.Value.key, cfg.Value.baseUrl, cfg.Value.chatModel, input);
            if (r.Report == null) { SetStatus(r.Error ?? "生成失败"); return; }

            ApplyReport(r.Report);
            CopyPoster();
            SetStatus("生成成功，命理图已复制到剪贴板；点击图片可放大", true);
        }
        catch (Exception ex)
        {
            SetStatus("生成失败：" + ex.Message);
        }
        finally { SetBusy(false); }
    }

    internal void ApplyReport(FateReport report)
    {
        _report = report;
        _chart?.Dispose();
        _chart = FateKLineRenderer.Render(report.chartPoints, 880, 160);
        picPoster.Image = null;
        _poster?.Dispose();
        _poster = FatePosterRenderer.Render(report, _chart);
        picPoster.Image = _poster;
    }

    private void CopyPoster()
    {
        if (_poster == null) return;
        try { Clipboard.SetImage(new Bitmap(_poster)); }
        catch { /* 剪贴板占用时忽略，界面仍展示 */ }
    }

    private void ShowPosterZoom()
    {
        if (_poster == null) { SetStatus("请先生成命理图"); return; }
        var wa = Screen.FromControl(Panel).WorkingArea;
        var view = new Form
        {
            Text = Ui.AppTitle,
            Size = new Size(Math.Min(1180, wa.Width - 40), Math.Min(1020, wa.Height - 40)),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = Theme.Bg,
            ForeColor = Theme.Text,
            MinimizeBox = false,
            MaximizeBox = true,
            KeyPreview = true,
        };
        try { view.Icon = host.Icon; } catch { }
        var bar = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Theme.Bg };
        var btn = Ui.Ghost("关闭", new Point(24, 10), new Size(200, 44));
        bar.Resize += (_, _) => { btn.Width = Math.Max(160, bar.ClientSize.Width - 48); };
        btn.Click += (_, _) => view.Close();
        bar.Controls.Add(btn);
        var pic = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Theme.Bg,
            Image = _poster
        };
        view.Controls.Add(pic);
        view.Controls.Add(bar);
        view.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) view.Close(); };
        view.Shown += (_, _) => btn.Width = Math.Max(160, bar.ClientSize.Width - 48);
        view.Show(Panel.FindForm());
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        btnGenerate.Enabled = !busy;
        cmbConfig.Enabled = !busy;
        cmbGender.Enabled = !busy;
    }

    private void SetStatus(string text, bool ok = false)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = ok ? Theme.Green : Theme.Amber;
    }

    private void DisposeUi()
    {
        if (_disposed) return;
        _disposed = true;
        try { picPoster.Image = null; } catch { }
        _chart?.Dispose(); _chart = null;
        _poster?.Dispose(); _poster = null;
    }
}
