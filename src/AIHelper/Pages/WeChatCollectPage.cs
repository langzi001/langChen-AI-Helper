using System.Diagnostics;
using System.Drawing;
using System.Text;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>
/// 数据收集整理页：微信群聊收集 + AI 分析。
/// 对接微信（登录检测 → 密钥解密 → 加载群聊）→ 收集前一天 → DeepSeek 分析 + 长图 + 剪贴板。
/// </summary>
public class WeChatCollectPage
{
    private readonly MainForm host;
    public Panel Panel { get; }

    private readonly ComboBox cmbGroup;
    private readonly TextBox txtPaste;
    private readonly Label lblTip;

    // 群聊 display -> username 映射
    private readonly Dictionary<string, string> groups = new();

    // 最近一次导出的 txt（供 AI 分析优先使用）
    private string? lastExportTxt;

    public WeChatCollectPage(MainForm host)
    {
        this.host = host;
        Panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Visible = false };

        var lblTitle = new Label
        {
            Text = "微信 · 群聊数据收集", Font = Theme.FontPanel, ForeColor = Theme.White, BackColor = Theme.Bg,
            Size = new Size(430, 30), Location = new Point(20, 6), TextAlign = ContentAlignment.MiddleCenter
        };
        Panel.Controls.Add(lblTitle);

        var btnConnect = MakeButton("对接微信", Theme.Green, Theme.GreenH, new Point(20, 40), new Size(414, 40));
        btnConnect.Click += async (s, e) => await ConnectAsync();
        Panel.Controls.Add(btnConnect);

        Panel.Controls.Add(MakeLabel("点「对接微信」自动关联并加载群聊，选群后点下方按钮收集前一天数据，再点「AI分析」", new Point(20, 86)));
        Panel.Controls.Add(MakeLabel("选择群聊（可搜索）", new Point(20, 108)));

        cmbGroup = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems, Font = Theme.FontLbl,
            BackColor = Theme.Input, ForeColor = Theme.White, FlatStyle = FlatStyle.Flat,
            Size = new Size(414, 26), Location = new Point(20, 126)
        };
        Panel.Controls.Add(cmbGroup);

        var btnReadYesterday = MakeButton("收集前一天聊天数据", Theme.Cyan, Theme.CyanH, new Point(20, 160), new Size(414, 40));
        btnReadYesterday.Click += async (s, e) => await CollectAsync();
        Panel.Controls.Add(btnReadYesterday);

        Panel.Controls.Add(MakeLabel("分析结果（DeepSeek 分析后回填到这里）", new Point(20, 208)));

        txtPaste = new TextBox
        {
            Multiline = true, ScrollBars = ScrollBars.Vertical, Font = Theme.FontLbl,
            BackColor = Theme.Input, ForeColor = Theme.White, BorderStyle = BorderStyle.FixedSingle,
            Size = new Size(414, 230), Location = new Point(20, 226)
        };
        Panel.Controls.Add(txtPaste);

        var btnSendToAI = MakeButton("AI分析", Theme.Blue, Theme.BlueH, new Point(20, 462), new Size(414, 40));
        btnSendToAI.Click += async (s, e) => await AnalyzeAsync();
        Panel.Controls.Add(btnSendToAI);

        lblTip = new Label
        {
            Text = "", Font = Theme.FontTip, ForeColor = Theme.Amber, BackColor = Theme.Bg,
            Size = new Size(430, 30), Location = new Point(20, 508), TextAlign = ContentAlignment.MiddleCenter
        };
        Panel.Controls.Add(lblTip);

        var btnBack = MakeButton("返回", Theme.Gray, Theme.GrayH, new Point(20, 544), new Size(414, 40));
        btnBack.Click += (s, e) => host.ShowPanel("life");
        Panel.Controls.Add(btnBack);
    }

    /// <summary>进入本页时刷新状态。</summary>
    public void OnEnter() => lblTip.Text = "";

    private async Task ConnectAsync()
    {
        lblTip.Text = "";

        // 快速检查 Python 环境（主线程，不阻塞）
        if (WeChatBridge.FindPython() == null)
        {
            ShowTip("未找到 Python 运行环境", MessageBoxIcon.Warning);
            return;
        }

        try
        {
            // 1) 检测登录（后台线程，不碰 UI）
            var login = await Task.Run(() => WeChatBridge.CheckLogin());
            if (login == null)
            {
                ShowTip("对接失败：无法运行检测脚本", MessageBoxIcon.Warning);
                return;
            }
            if (!login.ok && !string.IsNullOrEmpty(login.error))
            {
                ShowTip("检测失败：" + login.error, MessageBoxIcon.Warning);
                return;
            }
            if (!login.logged_in)
            {
                lblTip.Text = "微信未登录，正在打开微信...";
                if (File.Exists(AppPaths.WechatPath))
                {
                    try { Process.Start(new ProcessStartInfo(AppPaths.WechatPath) { UseShellExecute = true }); } catch { }
                    ShowTip("微信未登录，已为你打开微信。\n请在微信里登录后，再点一次「对接微信」。", MessageBoxIcon.Information, "微信未登录");
                }
                else
                {
                    ShowTip("微信未登录，且未找到微信程序。", MessageBoxIcon.Warning);
                }
                return;
            }

            // 2) 密钥 + 解密（后台线程）
            lblTip.Text = "已检测到微信登录，正在后台关联并解密...";
            var decrypted = await Task.Run(() => WeChatBridge.KeyAndDecrypt());
            if (!decrypted)
            {
                ShowTip("后台关联失败。可能原因：\n1) 微信版本变化导致密钥提取失败\n2) 权限不足（可尝试以管理员身份运行）", MessageBoxIcon.Warning);
                return;
            }

            // 3) 加载群聊（后台线程）
            var r = await Task.Run(() => WeChatBridge.ListGroups());
            if (r == null || !r.ok || r.groups.Count == 0)
            {
                ShowTip("已成功关联微信，但未读取到群聊列表。", MessageBoxIcon.Information);
                return;
            }

            // 回到 UI 线程更新控件
            groups.Clear();
            cmbGroup.Items.Clear();
            foreach (var g in r.groups)
            {
                if (g.display == "" || g.username == "") continue;
                groups[g.display] = g.username;
                cmbGroup.Items.Add(g.display);
            }
            if (cmbGroup.Items.Count > 0) cmbGroup.SelectedIndex = 0;
            lblTip.Text = $"对接成功！已加载 {cmbGroup.Items.Count} 个群聊，请选择群聊后收集数据";
        }
        catch (Exception ex)
        {
            lblTip.Text = "对接出错：" + ex.Message;
        }
    }

    private async Task CollectAsync()
    {
        lblTip.Text = "";
        var sel = cmbGroup.Text.Trim();
        if (sel == "" || !groups.ContainsKey(sel))
        {
            if (sel.EndsWith("@chatroom"))
            {
                groups[sel] = sel; // 用户可能直接输入 wxid
            }
            else
            {
                lblTip.Text = "请先点「对接微信」，然后在下拉框选择一个群聊";
                MessageBox.Show("请先点「对接微信」加载群聊，然后在下拉框选择一个群聊。", "提示");
                return;
            }
        }
        var wxid = groups[sel];
        var yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

        lblTip.Text = $"正在收集 {yesterday} 的数据...";
        try
        {
            string? txt = null;
            int count = 0;
            var ok = await Task.Run(() =>
            {
                // 若解密目录不存在，先自动做一次密钥+解密
                if (!File.Exists(Path.Combine(AppPaths.Wx4Decrypted, "session", "session.db")))
                {
                    if (!WeChatBridge.KeyAndDecrypt())
                        return false;
                }

                var r = WeChatBridge.ExportGroup(wxid, yesterday);
                if (r == null || !r.ok) return false;

                if (!string.IsNullOrEmpty(r.txt) && File.Exists(r.txt)) txt = r.txt;
                count = r.count;
                return true;
            });

            if (!ok)
            {
                ShowTip($"未收集到 {yesterday} 的数据。\n可能该群前一天没有消息。", MessageBoxIcon.Information);
                return;
            }

            lastExportTxt = txt;

            // 回填到文本框（UI 线程）
            if (lastExportTxt != null)
            {
                try { txtPaste.Text = File.ReadAllText(lastExportTxt, Encoding.UTF8); } catch { }
            }
            lblTip.Text = $"已收集到 {count} 条消息（{yesterday}），可点「AI分析」";
        }
        catch (Exception ex)
        {
            lblTip.Text = "收集出错：" + ex.Message;
        }
    }

    private async Task AnalyzeAsync()
    {
        lblTip.Text = "";
        var group = cmbGroup.Text.Trim();
        if (group == "") { lblTip.Text = "请先选择群聊"; return; }

        // 确定要分析的文本：优先用收集导出的 txt，否则用文本框内容
        string? txt = lastExportTxt;
        if (txt == null || !File.Exists(txt))
        {
            var content = txtPaste.Text;
            if (string.IsNullOrWhiteSpace(content)) { lblTip.Text = "请先收集前一天数据"; return; }
            var yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            var safeGroup = new string(group.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
            txt = Path.Combine(AppPaths.Wx4Export, $"{safeGroup}_{yesterday}_manual.txt");
            try { File.WriteAllText(txt, content, new UTF8Encoding(false)); } catch { }
        }
        if (txt == null || !File.Exists(txt)) { lblTip.Text = "未能生成聊天记录文本，无法分析"; return; }

        // 检查默认 AI
        var def = ConfigService.GetDefaultAi();
        if (def == null || string.IsNullOrWhiteSpace(def.Value.key))
        {
            MessageBox.Show("尚未配置默认 AI。\n请点击首页「AI 配置」，录入 AI 名称、网站、Key，并勾选「设为默认 AI」后保存。", "缺少默认 AI");
            lblTip.Text = "请先到「AI 配置」页面配置默认 AI";
            return;
        }

        lblTip.Text = "正在 AI 分析并生成图片，请稍候...";
        SetBusy(btnBusy: true);
        try
        {
            string? analysis = null;
            string? image = null;
            string? error = null;

            await Task.Run(async () =>
            {
                var content = File.ReadAllText(txt!, Encoding.UTF8);
                // 限制送入模型长度
                if (content.Length > 60000) content = content[..60000] + "\n……（内容过长已截断）";

                var result = await DeepSeekService.AnalyzeAsync(def.Value.key, content, def.Value.baseUrl, def.Value.model);
                if (result.Text == null)
                {
                    error = "分析失败：" + (result.Error ?? "AI 接口无响应或返回为空");
                    return;
                }

                analysis = result.Text;
                image = ReportRenderer.Render(analysis, group, AppPaths.ReportOutDir);
            });

            if (error != null)
            {
                lblTip.Text = error;
                MessageBox.Show(error, "错误");
                return;
            }

            if (analysis != null)
                txtPaste.Text = analysis;

            // 渲染图片已在后台线程完成；剪贴板复制必须在 UI 线程（STA）执行
            if (image != null && File.Exists(image))
            {
                ReportRenderer.CopyImageToClipboard(image);
                lblTip.Text = "分析完成，图片已复制到剪贴板（已保存留痕）";
            }
            else
                lblTip.Text = "分析完成，结论已显示在上方文本框";
        }
        catch (Exception ex)
        {
            lblTip.Text = "分析出错：" + ex.Message;
        }
        finally
        {
            SetBusy(btnBusy: false);
        }
    }

    private void ShowTip(string msg, MessageBoxIcon icon, string? title = null)
    {
        lblTip.Text = msg;
        MessageBox.Show(host, msg, title ?? "提示", MessageBoxButtons.OK, icon);
    }

    private void SetBusy(bool btnBusy)
    {
        // 避免 UI 假死；主按钮统一禁用较复杂，这里仅刷新界面
        host.BeginInvoke((Action)(() => Application.DoEvents()));
    }

    private Label MakeLabel(string text, Point loc) => new()
    {
        Text = text, Font = Theme.FontTip, ForeColor = Theme.Sub, BackColor = Theme.Bg,
        Size = new Size(430, 18), Location = loc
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
