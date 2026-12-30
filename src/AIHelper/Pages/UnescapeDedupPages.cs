using System.Drawing;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>去除转义页（对齐旧脚本：FlowLayoutPanel + 默认全选）。</summary>
public class UnescapePage : ToolPageBase
{
    public UnescapePage(MainForm host) : base(host, "去除转义")
    {
        Panel.Controls.Add(MakeLabel("输入字符串", new Point(20, 38)));
        var txtIn = MakeInput(new Point(20, 56), new Size(414, 80));
        Panel.Controls.Add(txtIn);

        Panel.Controls.Add(MakeLabel("选择要去除的转义（默认全选）", new Point(20, 140)));

        var flp = new FlowLayoutPanel
        {
            Location = new Point(20, 160), Size = new Size(414, 60),
            FlowDirection = FlowDirection.LeftToRight, WrapContents = true, BackColor = Color.Transparent
        };
        Panel.Controls.Add(flp);

        CheckBox MakeCheck(string text)
        {
            var cb = new CheckBox
            {
                Text = text, AutoSize = true, BackColor = Theme.Bg, ForeColor = Theme.Text,
                Checked = true
            };
            return cb;
        }

        var chkNL = MakeCheck("\\n 换行");
        var chkTab = MakeCheck("\\t 制表");
        var chkCR = MakeCheck("\\r 回车");
        var chkQuote = MakeCheck("\\\" 引号");
        var chkBS = MakeCheck("\\\\ 反斜杠");
        flp.Controls.Add(chkNL);
        flp.Controls.Add(chkTab);
        flp.Controls.Add(chkCR);
        flp.Controls.Add(chkQuote);
        flp.Controls.Add(chkBS);

        var btnRun = MakeButton("去除转义", Theme.Blue, Theme.BlueH, new Point(20, 224), new Size(414, 38));
        Panel.Controls.Add(btnRun);

        Panel.Controls.Add(MakeLabel("结果", new Point(20, 268)));
        var txtOut = MakeInput(new Point(20, 286), new Size(414, 90));
        txtOut.ReadOnly = true;
        Panel.Controls.Add(txtOut);

        var lblTip = MakeTip(new Point(20, 380));
        Panel.Controls.Add(lblTip);

        var btnCopy = MakeButton("复制结果", Theme.Amber, Theme.AmberH, new Point(20, 400), new Size(200, 40), Color.Black);
        Panel.Controls.Add(btnCopy);
        Panel.Controls.Add(MakeBackButton(new Point(234, 400)));

        btnRun.Click += (s, e) =>
        {
            lblTip.Text = "";
            var s0 = txtIn.Text;
            if (s0 == "") { lblTip.Text = "请输入字符串"; return; }
            txtOut.Text = ToolService.RemoveEscapes(s0, chkBS.Checked, chkQuote.Checked, chkNL.Checked, chkTab.Checked, chkCR.Checked);
            lblTip.Text = "已去除选中转义";
        };
        btnCopy.Click += (s, e) =>
        {
            if (txtOut.Text != "") { Clipboard.SetText(txtOut.Text); lblTip.Text = "已复制到剪贴板"; }
            else lblTip.Text = "结果为空，无可复制内容";
        };
    }
}

/// <summary>去重页（对齐旧脚本）。</summary>
public class DedupPage : ToolPageBase
{
    public DedupPage(MainForm host) : base(host, "去重")
    {
        Panel.Controls.Add(MakeLabel("输入数据（每行一条）", new Point(20, 38)));
        var txtIn = MakeInput(new Point(20, 56), new Size(414, 130));
        Panel.Controls.Add(txtIn);

        var btnRun = MakeButton("执行去重", Theme.Cyan, Theme.CyanH, new Point(20, 192), new Size(414, 38));
        Panel.Controls.Add(btnRun);

        var lblTip = MakeTip(new Point(20, 236));
        Panel.Controls.Add(lblTip);

        Panel.Controls.Add(MakeLabel("去重结果", new Point(20, 252)));
        var txtOut = MakeInput(new Point(20, 270), new Size(414, 100));
        txtOut.ReadOnly = true;
        Panel.Controls.Add(txtOut);

        var btnCopy = MakeButton("复制结果", Theme.Amber, Theme.AmberH, new Point(20, 378), new Size(200, 40), Color.Black);
        Panel.Controls.Add(btnCopy);
        Panel.Controls.Add(MakeBackButton(new Point(234, 378)));

        btnRun.Click += (s, e) =>
        {
            lblTip.Text = "";
            var text = txtIn.Text;
            if (string.IsNullOrWhiteSpace(text)) { txtOut.Text = ""; lblTip.Text = "请输入数据"; return; }
            var (result, dup) = ToolService.DedupLines(text);
            txtOut.Text = result;
            lblTip.Text = $"去重完成，共去除 {dup} 条重复数据";
        };
        btnCopy.Click += (s, e) =>
        {
            if (txtOut.Text != "") { Clipboard.SetText(txtOut.Text); lblTip.Text = "已复制到剪贴板"; }
            else lblTip.Text = "结果为空，无可复制内容";
        };
    }
}
