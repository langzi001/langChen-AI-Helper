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

        var lblTitle = new Label
        {
            Text = title, Font = Theme.FontPanel, ForeColor = Theme.White,
            BackColor = Theme.Bg, Size = new Size(430, 30), Location = new Point(20, 6),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Panel.Controls.Add(lblTitle);
    }

    /// <summary>返回按钮（固定 200x40，对齐旧脚本）。点击回到工具列表。</summary>
    protected Button MakeBackButton(Point loc)
    {
        var b = new Button
        {
            Text = "返回", FlatStyle = FlatStyle.Flat, BackColor = Theme.Gray, ForeColor = Theme.White,
            Font = Theme.FontBtnM, Size = new Size(200, 40), Location = loc, Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.MouseEnter += (s, e) => b.BackColor = Theme.GrayH;
        b.MouseLeave += (s, e) => b.BackColor = Theme.Gray;
        b.Click += (s, e) => host.ShowToolList();
        return b;
    }

    /// <summary>通用按钮（带 hover）。fore 可指定前景色（如复制按钮用黑字）。</summary>
    protected Button MakeButton(string text, Color c, Color ch, Point loc, Size size, Color? fore = null)
    {
        var b = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = fore ?? Theme.White,
            Font = Theme.FontBtnM, Size = size, Location = loc, Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.MouseEnter += (s, e) => b.BackColor = ch;
        b.MouseLeave += (s, e) => b.BackColor = c;
        return b;
    }

    /// <summary>无 hover 按钮（用于需要手动控制颜色的状态按钮，如标点页）。</summary>
    protected Button MakePlainButton(string text, Color c, Point loc, Size size, Color? fore = null)
    {
        var b = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = fore ?? Theme.White,
            Font = Theme.FontBtnM, Size = size, Location = loc, Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    protected Label MakeLabel(string text, Point loc) => new()
    {
        Text = text, Font = Theme.FontLbl, ForeColor = Theme.Sub, BackColor = Theme.Bg,
        Size = new Size(430, 18), Location = loc
    };

    protected Label MakeTip(Point loc) => new()
    {
        Text = "", Font = Theme.FontTip, ForeColor = Theme.Amber, BackColor = Theme.Bg,
        Size = new Size(430, 18), Location = loc
    };

    /// <summary>深色多行输入/输出框（对齐旧脚本 cInput 底白字）。</summary>
    protected TextBox MakeInput(Point loc, Size size) => new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Font = Theme.FontLbl,
        BackColor = Theme.Input, ForeColor = Theme.White, BorderStyle = BorderStyle.FixedSingle,
        Size = size, Location = loc
    };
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
        var cmbFrom = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown, Font = Theme.FontLbl,
            BackColor = Theme.Input, ForeColor = Theme.White, FlatStyle = FlatStyle.Flat,
            Size = new Size(414, 26), Location = new Point(20, 156)
        };
        cmbFrom.Items.AddRange(new object[] { "换行【\\n】", "换行 + 回车【\\n\\r】" });
        Panel.Controls.Add(cmbFrom);

        // 符号替换后的符号
        Panel.Controls.Add(MakeLabel("符号替换后的符号（可选择或自行输入）", new Point(20, 188)));
        var cmbTo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown, Font = Theme.FontLbl,
            BackColor = Theme.Input, ForeColor = Theme.White, FlatStyle = FlatStyle.Flat,
            Size = new Size(414, 26), Location = new Point(20, 206)
        };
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
