using System.Drawing;
using AIHelper.Common;
using AIHelper.Pet;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>桌宠功能页：宠物配置 + 召唤宠物。</summary>
public class PetPage
{
    private readonly MainForm host;

    public PetPage(MainForm host)
    {
        this.host = host;
    }

    /// <summary>新窗口置顶：非模态显示后立即激活到最前，确保新页面盖在其他窗口上面。</summary>
    private static void ShowOnTop(Form dlg)
    {
        dlg.TopMost = true;
        dlg.Show();
        dlg.Activate();
        dlg.BringToFront();
    }

    /// <summary>显示桌宠入口（从生活板块进入）。</summary>
    public void ShowEntry()
    {
        var dlg = new Form
        {
            Text = "桌宠", Size = new Size(470, 420),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedSingle,
            MaximizeBox = false, BackColor = Theme.Bg, Font = new Font("微软雅黑", 10f),
            TopMost = true   // 新窗口置顶，盖在其他窗口上面
        };
        Win32.MarkToolWindow(dlg);   // 不占任务栏 & 不进 Alt+Tab

        var lblTitle = new Label
        {
            Text = "桌宠", Font = Theme.FontTitle, ForeColor = Theme.White, BackColor = Theme.Bg,
            Size = new Size(430, 46), Location = new Point(20, 20), TextAlign = ContentAlignment.MiddleCenter
        };
        dlg.Controls.Add(lblTitle);

        var btnCfg = new Button
        {
            Text = "宠物配置", FlatStyle = FlatStyle.Flat, BackColor = Theme.Blue, ForeColor = Theme.White,
            Font = Theme.FontBtn, Size = new Size(380, 62), Location = new Point(45, 100), Cursor = Cursors.Hand
        };
        btnCfg.FlatAppearance.BorderSize = 0;
        btnCfg.Click += (s, e) => ShowPetConfig();
        dlg.Controls.Add(btnCfg);

        var btnSummon = new Button
        {
            Text = "召唤宠物", FlatStyle = FlatStyle.Flat, BackColor = Theme.Pink, ForeColor = Theme.White,
            Font = Theme.FontBtn, Size = new Size(380, 62), Location = new Point(45, 180), Cursor = Cursors.Hand
        };
        btnSummon.FlatAppearance.BorderSize = 0;
        btnSummon.Click += (s, e) => Summon();
        dlg.Controls.Add(btnSummon);

        var btnClose = new Button
        {
            Text = "关闭宠物", FlatStyle = FlatStyle.Flat, BackColor = Theme.Gray, ForeColor = Theme.White,
            Font = Theme.FontBtn, Size = new Size(380, 52), Location = new Point(45, 260), Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Click += (s, e) => PetManager.Stop();
        dlg.Controls.Add(btnClose);

        var btnBack = new Button
        {
            Text = "返回", FlatStyle = FlatStyle.Flat, BackColor = Theme.Gray, ForeColor = Theme.White,
            Font = Theme.FontBtn, Size = new Size(380, 52), Location = new Point(45, 320), Cursor = Cursors.Hand
        };
        btnBack.FlatAppearance.BorderSize = 0;
        btnBack.Click += (s, e) => dlg.Close();
        dlg.Controls.Add(btnBack);

        // 非模态：桌宠弹框与主面板互相独立，不阻塞主面板操作；新窗口置顶
        ShowOnTop(dlg);
    }

    private void ShowPetConfig()
    {
        var dlg = new Form
        {
            Text = "宠物配置", Size = new Size(470, 470),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedSingle,
            MaximizeBox = false, BackColor = Theme.Bg, Font = new Font("微软雅黑", 10f),
            TopMost = true   // 新窗口置顶，盖在其他窗口上面
        };
        Win32.MarkToolWindow(dlg);   // 不占任务栏 & 不进 Alt+Tab

        var lblTitle = new Label
        {
            Text = "宠物配置", Font = Theme.FontPanel, ForeColor = Theme.White, BackColor = Theme.Bg,
            Size = new Size(430, 30), Location = new Point(20, 10), TextAlign = ContentAlignment.MiddleCenter
        };
        dlg.Controls.Add(lblTitle);

        var lblTip = new Label
        {
            Text = "选择一个宠物（8 只猫，对齐 Clack Clack 阵容）", Font = Theme.FontTip, ForeColor = Theme.Sub, BackColor = Theme.Bg,
            Size = new Size(430, 20), Location = new Point(20, 44)
        };
        dlg.Controls.Add(lblTip);

        // 单选宠物列表
        var radioGroup = new Dictionary<string, RadioButton>();
        var types = PetRenderer.AllTypes;
        int x0 = 20, y0 = 70, cols = 3, cw = 135, ch = 34;
        for (int i = 0; i < types.Length; i++)
        {
            var rb = new RadioButton
            {
                Text = types[i], Font = Theme.FontLbl, ForeColor = Theme.White, BackColor = Theme.Bg,
                Size = new Size(cw, ch), Location = new Point(x0 + (i % cols) * (cw + 5), y0 + (i / cols) * ch)
            };
            radioGroup[types[i]] = rb;
            dlg.Controls.Add(rb);
        }

        // 敲键盘场景
        var chkKeyboard = new CheckBox
        {
            Text = "敲键盘场景（宠物呈敲键盘姿态）", Font = Theme.FontLbl, ForeColor = Theme.White, BackColor = Theme.Bg,
            Size = new Size(420, 24), Location = new Point(20, 210)
        };
        dlg.Controls.Add(chkKeyboard);

        // 宠物大小
        var lblSize = new Label
        {
            Text = "宠物大小：100%", Font = Theme.FontLbl, ForeColor = Theme.White, BackColor = Theme.Bg,
            Size = new Size(200, 24), Location = new Point(20, 244)
        };
        dlg.Controls.Add(lblSize);

        var trackSize = new TrackBar
        {
            Minimum = 0, Maximum = 2, Value = 2,
            TickStyle = TickStyle.BottomRight, TickFrequency = 1,
            Size = new Size(414, 42), Location = new Point(20, 270),
            BackColor = Theme.Bg
        };
        // 三个刻度对应 30/60/100
        trackSize.Scroll += (s, e) =>
        {
            int[] vals = { 30, 60, 100 };
            lblSize.Text = $"宠物大小：{vals[trackSize.Value]}%";
        };
        dlg.Controls.Add(trackSize);

        // 加载现有配置
        var cfg = ConfigService.LoadPetConfig();
        if (cfg != null)
        {
            if (radioGroup.ContainsKey(cfg.type)) radioGroup[cfg.type].Checked = true;
            chkKeyboard.Checked = cfg.scene == "keyboard";
            // 恢复大小：100→2, 60→1, 30→0
            trackSize.Value = cfg.size >= 100 ? 2 : cfg.size >= 60 ? 1 : 0;
            int[] vals0 = { 30, 60, 100 };
            lblSize.Text = $"宠物大小：{vals0[trackSize.Value]}%";
        }
        else
        {
            radioGroup[types[0]].Checked = true;
        }

        var btnSave = new Button
        {
            Text = "确认配置", FlatStyle = FlatStyle.Flat, BackColor = Theme.Green, ForeColor = Theme.White,
            Font = Theme.FontBtnM, Size = new Size(414, 40), Location = new Point(20, 318), Cursor = Cursors.Hand
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (s, e) =>
        {
            var sel = radioGroup.FirstOrDefault(kv => kv.Value.Checked).Key;
            if (sel == null) { lblTip.Text = "请选择一个宠物"; return; }
            var scene = chkKeyboard.Checked ? "keyboard" : "normal";
            int[] vals = { 30, 60, 100 };
            int size = vals[trackSize.Value];
            if (!ConfigService.SavePetConfig(new PetConfig { type = sel, scene = scene, size = size }))
            { lblTip.Text = "配置写入失败，请重试"; return; }
            lblTip.Text = $"已保存宠物「{sel}」（大小 {size}%）";
        };
        dlg.Controls.Add(btnSave);

        var btnBack = new Button
        {
            Text = "返回", FlatStyle = FlatStyle.Flat, BackColor = Theme.Gray, ForeColor = Theme.White,
            Font = Theme.FontBtnM, Size = new Size(414, 40), Location = new Point(20, 366), Cursor = Cursors.Hand
        };
        btnBack.FlatAppearance.BorderSize = 0;
        btnBack.Click += (s, e) => dlg.Close();
        dlg.Controls.Add(btnBack);

        // 非模态：宠物配置弹框与桌宠入口、主面板互相独立，不阻塞操作；新窗口置顶
        ShowOnTop(dlg);
    }

    private void Summon()
    {
        var cfg = ConfigService.LoadPetConfig();
        if (cfg == null || string.IsNullOrWhiteSpace(cfg.type))
        {
            MessageBox.Show("尚未配置宠物。\n请先点击「宠物配置」选择一个宠物并确认。", "未配置宠物");
            return;
        }
        var scene = string.IsNullOrWhiteSpace(cfg.scene) ? "normal" : cfg.scene;
        int size = cfg.size >= 30 ? cfg.size : 100;   // 兼容旧配置（无 size 字段默认 100）
        PetManager.Summon(cfg.type, scene, size);
    }
}
