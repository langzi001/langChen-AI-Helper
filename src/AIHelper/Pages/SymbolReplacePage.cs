using System.Drawing;
using System.Text.RegularExpressions;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>工具页公共基类：提供标题 + 通用控件工厂（对齐旧脚本 AI-Helper.ps1）。</summary>
public abstract class ToolPageBase
{
    protected readonly MainForm host;
    public Panel Panel { get; }

    protected ToolPageBase(MainForm host, string title)
    {
        this.host = host;
        Panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        Panel.Controls.Add(new Label
        {
            Text = title, Font = Theme.FontPanel, ForeColor = Theme.Text,
            BackColor = Color.Transparent, Size = new Size(414, 28), Location = new Point(20, 6),
            TextAlign = ContentAlignment.MiddleLeft
        });
    }

    /// <summary>返回按钮（固定 200x40，对齐旧脚本）。点击回到工具列表。</summary>
    protected Button MakeBackButton(Point loc)
    {
        var b = Ui.Ghost("返回", loc, new Size(200, 40));
        b.Click += (s, e) => host.ShowToolList();
        return b;
    }

    /// <summary>通用按钮（带 hover）。fore 可指定前景色（如复制按钮用黑字）。</summary>
    protected Button MakeButton(string text, Color c, Color ch, Point loc, Size size, Color? fore = null)
        => Ui.Button(text, c, ch, loc, size, Theme.FontBtnM, fore ?? Theme.Text);

    /// <summary>无 hover 按钮（用于需要手动控制颜色的状态按钮，如标点页）。</summary>
    protected Button MakePlainButton(string text, Color c, Point loc, Size size, Color? fore = null)
        => Ui.Button(text, c, c, loc, size, Theme.FontBtnM, fore ?? Theme.Text);

    protected Label MakeLabel(string text, Point loc) => Ui.Label(text, loc);

    protected Label MakeTip(Point loc) => Ui.Tip(loc);

    /// <summary>深色多行输入/输出框（对齐旧脚本 cInput 底白字）。</summary>
    protected TextBox MakeInput(Point loc, Size size) => Ui.Input(loc, size, multiline: true);
}

/// <summary>符号替换页（对齐旧脚本：执行 + 压缩两个按钮）。</summary>
public class SymbolReplacePage : ToolPageBase
{
    public SymbolReplacePage(MainForm host) : base(host, "符号替换")
    {
        // 原始文本
        Panel.Controls.Add(MakeLabel("原始文本", new Point(20, 38)));
        var txtOriginal = MakeInput(new Point(20, 56), new Size(414, 76));
        Panel.Controls.Add(txtOriginal);

        // 原始替换的符号
        Panel.Controls.Add(MakeLabel("原始替换的符号（可选择或自行输入）", new Point(20, 138)));
        var cmbFrom = Ui.Combo(new Point(20, 156), new Size(414, 26));
        cmbFrom.Items.AddRange(new object[] { "换行【\\n】", "换行 + 回车【\\n\\r】" });
        Panel.Controls.Add(cmbFrom);

        // 符号替换后的符号
        Panel.Controls.Add(MakeLabel("符号替换后的符号（可选择或自行输入）", new Point(20, 188)));
        var cmbTo = Ui.Combo(new Point(20, 206), new Size(414, 26));
        cmbTo.Items.AddRange(new object[] { "双引号 + 逗号 + 换行【\",\\n\"】", "逗号 + 换行【,\\n】" });
        Panel.Controls.Add(cmbTo);

        var lblTip = MakeTip(new Point(20, 238));
        Panel.Controls.Add(lblTip);

        // 执行 + 压缩
        var btnRun = MakeButton("执行", Theme.Blue, Theme.BlueH, new Point(20, 258), new Size(200, 42));
        var btnCompact = MakeButton("压缩", Theme.Green, Theme.GreenH, new Point(234, 258), new Size(200, 42));
        Panel.Controls.Add(btnRun);
        Panel.Controls.Add(btnCompact);

        // 结果
        Panel.Controls.Add(MakeLabel("结果", new Point(20, 306)));
        var txtResult = MakeInput(new Point(20, 324), new Size(414, 76));
        txtResult.ReadOnly = true;
        Panel.Controls.Add(txtResult);

        // 复制 + 返回
        var btnCopy = MakeButton("复制结果", Theme.Amber, Theme.AmberH, new Point(20, 408), new Size(200, 40), Color.Black);
        Panel.Controls.Add(btnCopy);
        Panel.Controls.Add(MakeBackButton(new Point(234, 408)));

        // 事件（对齐旧脚本）
        btnRun.Click += (s, e) =>
        {
            lblTip.Text = "";
            var src = txtOriginal.Text;
            var from = ToolService.UnescapeSymbol(ResolveCombo(cmbFrom));
            var to = ToolService.UnescapeSymbol(ResolveCombo(cmbTo));
            if (src == "") { txtResult.Text = ""; lblTip.Text = "请输入原始文本"; return; }
            txtResult.Text = from != "" ? src.Replace(from, to) : src;
        };
        btnCompact.Click += (s, e) =>
        {
            txtResult.Text = Regex.Replace(txtResult.Text, "\r\n|\n|\r", "");
            lblTip.Text = "已压缩为一行";
        };
        btnCopy.Click += (s, e) =>
        {
            if (txtResult.Text != "") { Clipboard.SetText(txtResult.Text); lblTip.Text = "已复制到剪贴板"; }
            else lblTip.Text = "结果为空，无可复制内容";
        };
    }

    private static string ResolveCombo(ComboBox cmb)
    {
        var t = cmb.Text;
        switch (t)
        {
            case "换行【\\n】": return "\\n";
            case "换行 + 回车【\\n\\r】": return "\\n\\r";
            case "双引号 + 逗号 + 换行【\",\\n\"】": return "\",\\n\"";
            case "逗号 + 换行【,\\n】": return ",\\n";
            default: return t;
        }
    }
}
