using System.Drawing;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>AI 配置页：多配置管理 + 加密 key + 默认配置。</summary>
public class AIConfigPage
{
    private readonly MainForm host;
    public Panel Panel { get; }

    private readonly ComboBox cmbName;
    private readonly TextBox txtUrl;
    private readonly TextBox txtKey;
    private readonly TextBox txtModel;
    private readonly CheckBox chkDefault;
    private readonly TextBox txtList;
    private readonly Label lblTip;

    public AIConfigPage(MainForm host)
    {
        this.host = host;
        Panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        var lblTitle = new Label
        {
            Text = "AI 配置", Font = Theme.FontTitle, ForeColor = Theme.White,
            BackColor = Theme.Bg, Size = new Size(430, 46), Location = new Point(20, 20),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Panel.Controls.Add(lblTitle);

        // 名称
        Panel.Controls.Add(MakeLabel("AI 名称", new Point(20, 78)));
        cmbName = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems, Font = Theme.FontLbl,
            BackColor = Theme.Input, ForeColor = Theme.White, FlatStyle = FlatStyle.Flat,
            Size = new Size(414, 26), Location = new Point(20, 96)
        };
        cmbName.SelectedIndexChanged += (s, e) => LoadByName(cmbName.Text);
        Panel.Controls.Add(cmbName);

        // 网站
        Panel.Controls.Add(MakeLabel("网站（API 地址）", new Point(20, 132)));
        txtUrl = MakeTextBox(new Point(20, 150));
        Panel.Controls.Add(txtUrl);

        // Key
        Panel.Controls.Add(MakeLabel("Key", new Point(20, 186)));
        txtKey = MakeTextBox(new Point(20, 204));
        Panel.Controls.Add(txtKey);

        // 模型名
        Panel.Controls.Add(MakeLabel("模型名（留空自动探测，或点右侧探测）", new Point(20, 240)));
        txtModel = MakeTextBox(new Point(20, 258));
        Panel.Controls.Add(txtModel);

        var btnDetect = MakeButton("探测模型", Theme.Cyan, Theme.CyanH, new Point(302, 258), new Size(132, 26));
        Panel.Controls.Add(btnDetect);

        // 默认
        chkDefault = new CheckBox
        {
            Text = "设为默认 AI", Font = Theme.FontLbl, ForeColor = Theme.White, BackColor = Theme.Bg,
            Size = new Size(200, 24), Location = new Point(20, 294)
        };
        Panel.Controls.Add(chkDefault);

        // 确认
        var btnSave = MakeButton("确认配置", Theme.Green, Theme.GreenH, new Point(20, 326), new Size(414, 40));
        Panel.Controls.Add(btnSave);

        // 列表
        Panel.Controls.Add(MakeLabel("已配置的 AI：", new Point(20, 378)));
        txtList = new TextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Theme.FontLbl,
            BackColor = Theme.Input, ForeColor = Theme.White, BorderStyle = BorderStyle.FixedSingle,
            Size = new Size(414, 150), Location = new Point(20, 398)
        };
        Panel.Controls.Add(txtList);

        lblTip = new Label
        {
            Text = "", Font = Theme.FontTip, ForeColor = Theme.Amber, BackColor = Theme.Bg,
            Size = new Size(430, 30), Location = new Point(20, 552), TextAlign = ContentAlignment.MiddleCenter
        };
        Panel.Controls.Add(lblTip);

        var btnBack = MakeButton("返回", Theme.Gray, Theme.GrayH, new Point(20, 586), new Size(414, 40));
        btnBack.Click += (s, e) => host.ShowPanel("home");
        Panel.Controls.Add(btnBack);

        btnSave.Click += (s, e) => Save();
        btnDetect.Click += async (s, e) => await DetectModelsAsync();

        // 进入时刷新（由 MainForm 在切换前调用 RefreshList 更合适，这里也提供）
        RefreshList();
    }

    /// <summary>进入配置页前调用：刷新名称下拉 + 列表。</summary>
    public void RefreshList()
    {
        var root = ConfigService.LoadAiConfig();
        cmbName.Items.Clear();
        foreach (var c in root.configs) cmbName.Items.Add(c.name);
        UpdateListDisplay(root);
        lblTip.Text = "";
    }

    private void LoadByName(string name)
    {
        var root = ConfigService.LoadAiConfig();
        var hit = root.configs.FirstOrDefault(c => c.name == name);
        if (hit == null) return;
        txtUrl.Text = hit.baseUrl;
        txtKey.Text = ConfigService.Decrypt(hit.key) ?? "";
        txtModel.Text = hit.model ?? "";
        chkDefault.Checked = hit.isDefault;
    }

    private async Task DetectModelsAsync()
    {
        var url = txtUrl.Text.Trim();
        var key = txtKey.Text.Trim();
        if (url == "") { lblTip.Text = "请先填写网站（API 地址）"; return; }
        if (key == "") { lblTip.Text = "请先填写 Key"; return; }

        lblTip.Text = "正在探测可用模型...";
        try
        {
            var models = await Task.Run(() => DeepSeekService.ListModelsAsync(key, url));
            if (models.Count == 0)
            {
                lblTip.Text = "未探测到模型（可能该接口不支持 /models），可留空自动回退";
                return;
            }

            if (models.Count == 1)
            {
                txtModel.Text = models[0];
                lblTip.Text = $"探测到 1 个模型，已填入：{models[0]}";
                return;
            }

            txtModel.Text = models[0];
            lblTip.Text = $"探测到 {models.Count} 个模型，已填入第一个：{models[0]}";
            // 若只想提示，可让用户自行查看，这里仅填充第一个；其余通过 MessageBox 展示
            MessageBox.Show(host, "可用模型：\n" + string.Join("\n", models), "探测结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            lblTip.Text = "探测出错：" + ex.Message;
        }
    }

    private void Save()
    {
        var name = cmbName.Text.Trim();
        var url = txtUrl.Text.Trim();
        var key = txtKey.Text.Trim();
        var model = txtModel.Text.Trim();

        if (name == "") { lblTip.Text = "请输入 AI 名称"; return; }
        if (url == "") { lblTip.Text = "请输入网站（API 地址）"; return; }
        if (key == "") { lblTip.Text = "请输入 Key"; return; }

        var encKey = ConfigService.Encrypt(key);
        if (encKey == null) { lblTip.Text = "Key 加密失败，请重试"; return; }

        var root = ConfigService.LoadAiConfig();

        // 若设为默认，先取消其它默认
        if (chkDefault.Checked)
            foreach (var c in root.configs) c.isDefault = false;

        var existing = root.configs.FirstOrDefault(c => c.name == name);
        if (existing != null)
        {
            existing.baseUrl = url;
            existing.key = encKey;
            existing.model = model;
            existing.isDefault = chkDefault.Checked;
        }
        else
        {
            root.configs.Add(new AiConfigItem { name = name, baseUrl = url, key = encKey, model = model, isDefault = chkDefault.Checked });
        }

        if (!ConfigService.SaveAiConfig(root)) { lblTip.Text = "配置写入失败，请重试"; return; }

        RefreshList();
        lblTip.Text = $"已保存 AI「{name}」" + (chkDefault.Checked ? "（默认）" : "");
    }

    private void UpdateListDisplay(AiConfigRoot root)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var c in root.configs)
        {
            var defMark = c.isDefault ? "【默认】" : "";
            var keyMark = string.IsNullOrWhiteSpace(c.key) ? "（key 未设置）" : "（key 已设置）";
            var modelMark = string.IsNullOrWhiteSpace(c.model) ? "（模型：自动探测）" : $"（模型：{c.model}）";
            sb.AppendLine($"{c.name} {defMark} {keyMark}");
            sb.AppendLine($"    {c.baseUrl}");
            sb.AppendLine($"    {modelMark}");
        }
        txtList.Text = sb.ToString();
    }

    private Label MakeLabel(string text, Point loc) => new()
    {
        Text = text, Font = Theme.FontLbl, ForeColor = Theme.Sub, BackColor = Theme.Bg,
        Size = new Size(430, 18), Location = loc
    };

    private TextBox MakeTextBox(Point loc) => new()
    {
        Font = Theme.FontLbl, BackColor = Theme.Input, ForeColor = Theme.White,
        BorderStyle = BorderStyle.FixedSingle, Size = new Size(414, 26), Location = loc
    };

    private Button MakeButton(string text, Color c, Color ch, Point loc, Size size)
    {
        var btn = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Theme.White,
            Font = Theme.FontBtnM, Size = size, Location = loc, Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.MouseEnter += (s, e) => btn.BackColor = ch;
        btn.MouseLeave += (s, e) => btn.BackColor = c;
        return btn;
    }
}
