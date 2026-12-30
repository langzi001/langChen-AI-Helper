using System.Drawing;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>
/// 生图页（生活模块）：
/// ① 输入文案 → ② 点「模板转换」让 AI 整理成生图提示词（展示、可编辑）
/// → ③ 点「生图」把整理后的提示词传给生图 API → ④ 预览/保存。
/// 全程 async/await，不阻塞 UI 线程；不影响其它模块。
/// </summary>
public class ImageGenPage
{
    /// <summary>已知免费生图模型，自动带出时优先选它们。</summary>
    private static readonly string[] FreeImageModels = { "Kwai-Kolors/Kolors", "cogview-3-flash" };

    private readonly MainForm host;
    public Panel Panel { get; }

    private readonly ComboBox cmbConfig;
    private readonly TextBox txtCopy;
    private readonly Button btnConvert;
    private readonly TextBox txtPrompt;
    private readonly TextBox txtModel;
    private readonly ComboBox cmbSize;
    private readonly Button btnGenerate;
    private readonly Button btnSave;
    private readonly Button btnCopy;
    private readonly Button btnUploadRef;
    private readonly Button btnRemoveRef;
    private readonly PictureBox picRef;
    private readonly Label lblStatus;
    private readonly PictureBox picPreview;

    private Bitmap? _current;
    private Bitmap? _refImage;      // 参考图（可选，图生图用）
    private byte[]? _refBytes;      // 参考图压缩后的 JPEG 字节，传给生图 API
    private bool _busy;   // 转换/生成期间防重入
    private int _modelLoadSeq;   // 模型带出查询的序号，防止快速切换配置时旧结果覆盖新结果

    public ImageGenPage(MainForm host)
    {
        this.host = host;
        Panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };
        Panel.Controls.Add(Ui.Title("AI 生图", new Point(20, 8)));

        // AI 配置选择（复用已保存的 AI 配置：baseUrl + 加密 key + 聊天模型）
        Panel.Controls.Add(Ui.Label("AI 配置", new Point(20, 48), 60));
        cmbConfig = Ui.Combo(new Point(88, 44), new Size(346, 26), listOnly: true);
        cmbConfig.SelectedIndexChanged += (s, e) => LoadModelFor(cmbConfig.Text);
        Panel.Controls.Add(cmbConfig);

        // ① 文案输入
        Panel.Controls.Add(Ui.Label("① 输入文案（想画什么，随便写）", new Point(20, 80)));
        txtCopy = Ui.Input(new Point(20, 100), new Size(414, 64), multiline: true);
        Panel.Controls.Add(txtCopy);

        // 模板转换小按钮 + 可选参考图上传（图生图：上传原图 + 文案 → 对原图做调整；不上传则纯文生图）
        btnConvert = Ui.Button("模板转换", Theme.Cyan, Theme.CyanH, new Point(20, 172), new Size(100, 30), Theme.FontBtnS);
        btnConvert.Click += (s, e) => OnConvert();
        Panel.Controls.Add(btnConvert);
        Panel.Controls.Add(new Label
        {
            Text = "整理成提示词", Font = Theme.FontTip, ForeColor = Theme.Sub,
            BackColor = Color.Transparent, Size = new Size(116, 22), Location = new Point(126, 177),
            TextAlign = ContentAlignment.MiddleLeft
        });
        btnUploadRef = Ui.Button("上传参考图", Theme.Blue, Theme.BlueH, new Point(246, 172), new Size(96, 30), Theme.FontBtnS);
        btnUploadRef.Click += (s, e) => OnUploadRef();
        Panel.Controls.Add(btnUploadRef);
        picRef = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Input,
            BorderStyle = BorderStyle.None, Size = new Size(30, 30), Location = new Point(348, 172)
        };
        Panel.Controls.Add(picRef);
        btnRemoveRef = Ui.Ghost("移除", new Point(382, 172), new Size(52, 30), Theme.FontBtnS);
        btnRemoveRef.Click += (s, e) => OnRemoveRef();
        btnRemoveRef.Enabled = false;
        Panel.Controls.Add(btnRemoveRef);

        // ② 生图提示词（转换结果展示，可编辑；生图以此为准）
        Panel.Controls.Add(Ui.Label("② 生图提示词（转换结果，可手动修改）", new Point(20, 210)));
        txtPrompt = Ui.Input(new Point(20, 230), new Size(414, 64), multiline: true);
        Panel.Controls.Add(txtPrompt);

        // 模型 + 尺寸
        Panel.Controls.Add(Ui.Label("生图模型", new Point(20, 302), 100));
        Panel.Controls.Add(Ui.Label("尺寸（可手输）", new Point(280, 302), 154));
        txtModel = Ui.Input(new Point(20, 322), new Size(250, 26));
        txtModel.PlaceholderText = "自动带出，可手动填写";
        Panel.Controls.Add(txtModel);
        cmbSize = Ui.Combo(new Point(280, 322), new Size(154, 26));
        cmbSize.Items.AddRange(new object[] { "1024x1024", "960x1280", "768x1024", "720x1440", "1440x720", "1344x768" });
        cmbSize.Text = "1024x1024";
        Panel.Controls.Add(cmbSize);

        // ③ 生图 + 保存 + 复制
        btnGenerate = Ui.Button("生  图", Theme.Green, Theme.GreenH, new Point(20, 360), new Size(160, 42));
        btnGenerate.Click += (s, e) => OnGenerate();
        Panel.Controls.Add(btnGenerate);
        btnSave = Ui.Button("保存图片", Theme.Blue, Theme.BlueH, new Point(192, 360), new Size(128, 42));
        btnSave.Click += (s, e) => OnSave();
        Panel.Controls.Add(btnSave);
        btnCopy = Ui.Button("复制图片", Theme.Cyan, Theme.CyanH, new Point(332, 360), new Size(102, 42));
        btnCopy.Click += (s, e) => OnCopy();
        Panel.Controls.Add(btnCopy);

        // 状态
        lblStatus = new Label
        {
            Text = "输入文案 → 模板转换 → 生图", Font = Theme.FontTip, ForeColor = Theme.Sub,
            BackColor = Color.Transparent, Size = new Size(414, 24), Location = new Point(20, 408),
            TextAlign = ContentAlignment.MiddleLeft
        };
        Panel.Controls.Add(lblStatus);

        // ④ 预览
        picPreview = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Input,
            BorderStyle = BorderStyle.None, Size = new Size(414, 160), Location = new Point(20, 434)
        };
        Panel.Controls.Add(picPreview);

        var btnBack = Ui.Ghost("返回", new Point(20, 604), new Size(414, 42));
        btnBack.Click += (s, e) => host.ShowPanel("life");
        Panel.Controls.Add(btnBack);

        // 进入页面时刷新配置列表（AI 配置页可能新增/修改了配置）
        Panel.VisibleChanged += (s, e) => { if (Panel.Visible) RefreshConfigs(); };
        Panel.Disposed += (s, e) => { _current?.Dispose(); _current = null; _refImage?.Dispose(); _refImage = null; _refBytes = null; };
        RefreshConfigs();
    }

    // ================= 配置 =================

    private void RefreshConfigs()
    {
        var root = ConfigService.LoadAiConfig();
        var prev = cmbConfig.Text;
        cmbConfig.Items.Clear();
        foreach (var c in root.configs) cmbConfig.Items.Add(c.name);
        if (cmbConfig.Items.Count == 0)
        {
            SetStatus("尚未配置 AI：请先到「AI 配置」添加（生图与文案整理都需要）");
            return;
        }
        var def = root.configs.FirstOrDefault(c => c.isDefault)?.name;
        var pick = root.configs.Any(c => c.name == prev) ? prev : (def ?? root.configs[0].name);
        cmbConfig.Text = pick;
        LoadModelFor(pick);
    }

    /// <summary>
    /// 切换配置时带出生图模型：先查该 API 模型列表筛出可生图模型（优先免费）；
    /// 列表带不出时用配置里记忆的生图模型；都没有则为空，支持手动填写。
    /// </summary>
    private async void LoadModelFor(string name)
    {
        var seq = ++_modelLoadSeq;
        var root = ConfigService.LoadAiConfig();
        var item = root.configs.FirstOrDefault(c => c.name == name);
        txtModel.Text = "";
        if (item == null) return;
        var key = ConfigService.Decrypt(item.key) ?? "";
        if (key == "") return;

        var models = await DeepSeekService.ListModelsAsync(key, item.baseUrl);
        if (seq != _modelLoadSeq) return;          // 已切换配置，丢弃过期结果
        if (txtModel.Text.Trim() != "") return;    // 查询期间用户已手填，不覆盖

        var imageModels = models.Where(m => ImageService.LooksLikeImageModel(m)).ToList();
        var remembered = (item.imageModel ?? "").Trim();
        string pick;
        if (remembered != "" && (imageModels.Count == 0 || imageModels.Contains(remembered)))
            pick = remembered;                     // 配置记忆可用（API 列表未否定它）
        else if (imageModels.Count > 0)
            pick = imageModels.FirstOrDefault(m => FreeImageModels.Any(f => string.Equals(f, m, StringComparison.OrdinalIgnoreCase)))
                   ?? imageModels[0];              // API 带出的可生图模型，免费优先
        else
            pick = "";                             // 带不出来 → 为空，手动填
        txtModel.Text = pick;
    }

    /// <summary>取当前所选配置（解密 key）；未选择返回 null。</summary>
    private (string name, string baseUrl, string key, string chatModel)? GetSelectedConfig()
    {
        var name = cmbConfig.Text;
        if (string.IsNullOrWhiteSpace(name)) return null;
        var root = ConfigService.LoadAiConfig();
        var item = root.configs.FirstOrDefault(c => c.name == name);
        if (item == null) return null;
        return (item.name, item.baseUrl, ConfigService.Decrypt(item.key) ?? "", item.model ?? "");
    }

    /// <summary>把生图模型记忆到所选配置的 imageModel（不影响其它字段）。</summary>
    private void SaveImageModelToConfig(string name, string model)
    {
        try
        {
            var root = ConfigService.LoadAiConfig();
            var item = root.configs.FirstOrDefault(c => c.name == name);
            if (item != null && item.imageModel != model)
            {
                item.imageModel = model;
                ConfigService.SaveAiConfig(root);
            }
        }
        catch { /* 记忆失败不影响生图 */ }
    }

    // ================= ② 模板转换 =================

    private async void OnConvert()
    {
        if (_busy) return;
        var raw = txtCopy.Text.Trim();
        if (raw == "") { SetStatus("请先在上方输入文案"); return; }
        var cfg = GetSelectedConfig();
        if (cfg == null) { SetStatus("请先在「AI 配置」里添加并保存一个 AI"); return; }
        if (cfg.Value.key == "") { SetStatus("所选 AI 配置未设置 Key"); return; }

        SetBusy(true);
        SetStatus("AI 正在整理文案…");
        try
        {
            var r = await ImageService.RefinePromptAsync(cfg.Value.key, cfg.Value.baseUrl, cfg.Value.chatModel, raw, _refBytes != null);
            if (r.Prompt != null)
            {
                txtPrompt.Text = r.Prompt;
                SetStatus("整理完成，可修改后点「生图」", true);
            }
            else SetStatus(r.Error ?? "整理失败");
        }
        finally { SetBusy(false); }
    }

    // ================= 参考图上传（可选，图生图） =================

    /// <summary>选择本地图片作为参考图：缩放至最长边 1280、转 JPEG 压缩后供 API 使用。</summary>
    private void OnUploadRef()
    {
        if (_busy) return;
        using var dlg = new OpenFileDialog
        {
            Title = "选择参考图（可选，用于对原图做调整）",
            Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp|所有文件|*.*"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            Bitmap loaded;
            using (var fs = File.OpenRead(dlg.FileName))
            using (var tmp = new Bitmap(fs))
                loaded = new Bitmap(tmp);   // 复制一份，脱离文件流，避免占用文件

            // 最长边超过 1280 时等比缩小，控制请求体大小
            int maxSide = Math.Max(loaded.Width, loaded.Height);
            if (maxSide > 1280)
            {
                double k = 1280.0 / maxSide;
                var scaled = new Bitmap(Math.Max(1, (int)(loaded.Width * k)), Math.Max(1, (int)(loaded.Height * k)));
                using (var g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(loaded, 0, 0, scaled.Width, scaled.Height);
                }
                loaded.Dispose();
                loaded = scaled;
            }

            _refImage?.Dispose();
            _refImage = loaded;
            _refBytes = EncodeJpeg(loaded, 90L);
            picRef.Image = _refImage;
            btnRemoveRef.Enabled = true;
            SetStatus("已上传参考图：生图将基于原图调整（需硅基流动 Kolors 等支持图生图的模型）", true);
        }
        catch (Exception ex)
        {
            SetStatus("参考图读取失败：" + ex.Message);
        }
    }

    private void OnRemoveRef()
    {
        if (_busy) return;
        _refImage?.Dispose();
        _refImage = null;
        _refBytes = null;
        picRef.Image = null;
        btnRemoveRef.Enabled = false;
        SetStatus("已移除参考图，恢复纯文生图");
    }

    /// <summary>位图编码为 JPEG 字节（指定质量）。</summary>
    private static byte[] EncodeJpeg(Bitmap bmp, long quality)
    {
        var codec = System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders()
            .First(c => c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid);
        using var ep = new System.Drawing.Imaging.EncoderParameters(1);
        ep.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
        using var ms = new MemoryStream();
        bmp.Save(ms, codec, ep);
        return ms.ToArray();
    }

    // ================= ③ 生图 =================

    private async void OnGenerate()
    {
        if (_busy) return;
        var cfg = GetSelectedConfig();
        if (cfg == null) { SetStatus("请先在「AI 配置」里添加并保存一个 AI"); return; }
        if (cfg.Value.key == "") { SetStatus("所选 AI 配置未设置 Key"); return; }
        var model = txtModel.Text.Trim();
        if (model == "") { SetStatus("请填写生图模型 ID（如 cogview-3-flash / Kwai-Kolors/Kolors）"); return; }

        var prompt = txtPrompt.Text.Trim();
        SetBusy(true);
        try
        {
            // 兜底：未点模板转换直接生图 → 自动先整理文案
            if (prompt == "")
            {
                var raw = txtCopy.Text.Trim();
                if (raw == "") { SetStatus("请输入文案或生图提示词"); return; }
                SetStatus("未转换，先自动整理文案…");
                var r = await ImageService.RefinePromptAsync(cfg.Value.key, cfg.Value.baseUrl, cfg.Value.chatModel, raw, _refBytes != null);
                if (r.Prompt == null) { SetStatus(r.Error ?? "整理失败"); return; }
                txtPrompt.Text = r.Prompt;
                prompt = r.Prompt;
            }

            SaveImageModelToConfig(cfg.Value.name, model);
            var size = cmbSize.Text.Trim();
            if (size == "") size = "1024x1024";

            SetStatus(_refBytes != null ? "基于参考图生成中，请稍候（约 5–30 秒）…" : "生成中，请稍候（约 5–30 秒）…");
            var result = await ImageService.GenerateAsync(cfg.Value.key, cfg.Value.baseUrl, model, prompt, size, referenceImage: _refBytes);
            if (result.Image != null)
            {
                _current?.Dispose();
                _current = result.Image;
                picPreview.Image = _current;
                SetStatus("生成成功，可点「保存图片」", true);
            }
            else SetStatus(result.Error ?? "生成失败");
        }
        finally { SetBusy(false); }
    }

    // ================= ④ 复制 =================

    /// <summary>把当前生成图复制到剪贴板（克隆位图，原图释放不影响已复制内容）。</summary>
    private void OnCopy()
    {
        if (_current == null) { SetStatus("暂无可复制的图片，请先生图"); return; }
        try
        {
            Clipboard.SetImage(new Bitmap(_current));
            SetStatus("已复制到剪贴板，可直接粘贴（微信/文档等）", true);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            SetStatus("复制失败：剪贴板被其他程序占用，请再点一次");
        }
        catch (Exception ex)
        {
            SetStatus("复制失败：" + ex.Message);
        }
    }

    // ================= ⑤ 保存 =================

    private void OnSave()
    {
        if (_current == null) { SetStatus("暂无可保存的图片，请先生图"); return; }
        using var dlg = new SaveFileDialog
        {
            Filter = "PNG 图片|*.png|JPEG 图片|*.jpg",
            FileName = $"生图_{DateTime.Now:yyyyMMdd_HHmmss}.png"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            var fmt = dlg.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                ? System.Drawing.Imaging.ImageFormat.Jpeg
                : System.Drawing.Imaging.ImageFormat.Png;
            _current.Save(dlg.FileName, fmt);
            SetStatus("已保存：" + dlg.FileName, true);
        }
        catch (Exception ex)
        {
            SetStatus("保存失败：" + ex.Message);
        }
    }

    // ================= 辅助 =================

    private void SetBusy(bool busy)
    {
        _busy = busy;
        btnConvert.Enabled = !busy;
        btnGenerate.Enabled = !busy;
        btnSave.Enabled = !busy;
        btnCopy.Enabled = !busy;
        btnUploadRef.Enabled = !busy;
        btnRemoveRef.Enabled = !busy && _refBytes != null;
    }

    private void SetStatus(string text, bool ok = false)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = ok ? Theme.Green : Theme.Amber;
    }

}