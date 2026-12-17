using System.Drawing;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>JSON 格式化页（对齐旧脚本布局与文案）。</summary>
public class JsonFormatPage : ToolPageBase
{
    public JsonFormatPage(MainForm host) : base(host, "JSON 格式化")
    {
        Panel.Controls.Add(MakeLabel("输入 JSON 字符串", new Point(20, 38)));
        var txtIn = MakeInput(new Point(20, 56), new Size(414, 80));
        Panel.Controls.Add(txtIn);

        var btnRun = MakeButton("格式化 JSON", Theme.Blue, Theme.BlueH, new Point(20, 144), new Size(414, 38));
        Panel.Controls.Add(btnRun);

        var lblTip = MakeTip(new Point(20, 188));
        Panel.Controls.Add(lblTip);

        Panel.Controls.Add(MakeLabel("结果", new Point(20, 204)));
        var txtOut = MakeInput(new Point(20, 222), new Size(414, 140));
        txtOut.ReadOnly = true;
        Panel.Controls.Add(txtOut);

        var btnCopy = MakeButton("复制结果", Theme.Amber, Theme.AmberH, new Point(20, 370), new Size(200, 40), Color.Black);
        Panel.Controls.Add(btnCopy);
        Panel.Controls.Add(MakeBackButton(new Point(234, 370)));

        btnRun.Click += (s, e) =>
        {
            lblTip.Text = "";
            var r = ToolService.FormatJsonInput(txtIn.Text);
            if (r == null) { txtOut.Text = ""; lblTip.Text = "无法识别为 JSON，请检查输入"; }
            else { txtOut.Text = r; lblTip.Text = "格式化完成"; }
        };
        btnCopy.Click += (s, e) =>
        {
            if (txtOut.Text != "") { Clipboard.SetText(txtOut.Text); lblTip.Text = "已复制到剪贴板"; }
            else lblTip.Text = "结果为空，无可复制内容";
        };
    }
}

/// <summary>中英标点转换页（两段式：灰 → 高亮变绿 → 再点转换，对齐旧脚本）。</summary>
public class PunctuationPage : ToolPageBase
{
    private static readonly char[] enPunctChars = new[] { ',', '.', '?', '!', ';', ':', '"', '\'', '(', ')', '[', ']', '<', '>' };
    private static readonly char[] cnPunctChars = new[] { '，', '。', '？', '！', '；', '：', '“', '”', '‘', '’', '（', '）', '【', '】', '《', '》', '、' };

    private string punctState = "none";
    private readonly Button btnToCN;
    private readonly Button btnToEN;
    private readonly RichTextBox rtbPunct;
    private readonly Label lblTip;

    public PunctuationPage(MainForm host) : base(host, "中英文标点互换")
    {
        Panel.Controls.Add(MakeLabel("输入文本", new Point(20, 38)));
        rtbPunct = new RichTextBox
        {
            Multiline = true, ScrollBars = RichTextBoxScrollBars.Vertical, Font = Theme.FontLbl,
            BackColor = Color.White, ForeColor = Color.Black, BorderStyle = BorderStyle.FixedSingle,
            DetectUrls = false, Size = new Size(414, 150), Location = new Point(20, 56)
        };
        Panel.Controls.Add(rtbPunct);

        btnToCN = MakePlainButton("转中文标点", Theme.Gray, new Point(20, 214), new Size(200, 44));
        btnToEN = MakePlainButton("转英文标点", Theme.Gray, new Point(234, 214), new Size(200, 44));
        Panel.Controls.Add(btnToCN);
        Panel.Controls.Add(btnToEN);

        lblTip = MakeTip(new Point(20, 264));
        lblTip.ForeColor = Theme.Sub;
        lblTip.Text = "点击按钮先高亮待转字符，再次点击执行转换";
        lblTip.TextAlign = ContentAlignment.MiddleCenter;
        Panel.Controls.Add(lblTip);

        var btnCopy = MakeButton("复制文本", Theme.Amber, Theme.AmberH, new Point(20, 300), new Size(200, 40), Color.Black);
        Panel.Controls.Add(btnCopy);
        Panel.Controls.Add(MakeBackButton(new Point(234, 300)));

        // 两段式逻辑（对齐旧脚本）
        btnToCN.Click += (s, e) =>
        {
            if (punctState == "toCN")
            {
                rtbPunct.Text = ToolService.ConvertPunctuation(rtbPunct.Text, "toCN");
                btnToCN.BackColor = Theme.Gray;
                punctState = "none";
                lblTip.Text = "已转换为中文标点";
            }
            else
            {
                HighlightChars(enPunctChars);
                btnToCN.BackColor = Theme.Green;
                btnToEN.BackColor = Theme.Gray;
                punctState = "toCN";
                lblTip.Text = "已高亮英文标点（黄色），再次点击执行转换";
            }
        };
        btnToEN.Click += (s, e) =>
        {
            if (punctState == "toEN")
            {
                rtbPunct.Text = ToolService.ConvertPunctuation(rtbPunct.Text, "toEN");
                btnToEN.BackColor = Theme.Gray;
                punctState = "none";
                lblTip.Text = "已转换为英文标点";
            }
            else
            {
                HighlightChars(cnPunctChars);
                btnToEN.BackColor = Theme.Green;
                btnToCN.BackColor = Theme.Gray;
                punctState = "toEN";
                lblTip.Text = "已高亮中文标点（黄色），再次点击执行转换";
            }
        };
        btnCopy.Click += (s, e) =>
        {
            if (rtbPunct.Text != "") { Clipboard.SetText(rtbPunct.Text); lblTip.Text = "已复制到剪贴板"; }
            else lblTip.Text = "文本为空，无可复制内容";
        };
    }

    /// <summary>高亮 RichTextBox 中指定字符（白底黑字 + 黄色高亮标点）。</summary>
    private void HighlightChars(char[] chars)
    {
        var set = new HashSet<char>(chars);
        rtbPunct.SelectAll();
        rtbPunct.SelectionBackColor = Color.White;
        rtbPunct.SelectionColor = Color.Black;
        var text = rtbPunct.Text;
        for (int i = 0; i < text.Length; i++)
        {
            if (set.Contains(text[i]))
            {
                rtbPunct.Select(i, 1);
                rtbPunct.SelectionBackColor = Color.FromArgb(253, 224, 71);
            }
        }
        rtbPunct.Select(0, 0);
    }
}

/// <summary>时间戳转换页（对齐旧脚本）。</summary>
public class TimestampPage : ToolPageBase
{
    public TimestampPage(MainForm host) : base(host, "时间戳转换")
    {
        Panel.Controls.Add(MakeLabel("转换格式", new Point(20, 38)));
        var cmbMode = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.FontLbl,
            Size = new Size(414, 26), Location = new Point(20, 56)
        };
        cmbMode.Items.AddRange(new object[] {
            "时间戳(秒) → 日期时间【yyyy-MM-dd HH:mm:ss】",
            "时间戳(毫秒) → 日期时间【yyyy-MM-dd HH:mm:ss.fff】",
            "日期时间【yyyy-MM-dd HH:mm:ss】→ 时间戳(秒)",
            "日期时间【yyyy-MM-dd HH:mm:ss】→ 时间戳(毫秒)"
        });
        cmbMode.SelectedIndex = 0;
        Panel.Controls.Add(cmbMode);

        Panel.Controls.Add(MakeLabel("输入内容", new Point(20, 90)));
        var txtIn = new TextBox
        {
            Font = Theme.FontLbl, BackColor = Theme.Input, ForeColor = Theme.White,
            BorderStyle = BorderStyle.FixedSingle, Size = new Size(414, 26), Location = new Point(20, 108)
        };
        Panel.Controls.Add(txtIn);

        var btnRun = MakeButton("转换", Theme.Blue, Theme.BlueH, new Point(20, 140), new Size(414, 38));
        Panel.Controls.Add(btnRun);

        Panel.Controls.Add(MakeLabel("结果", new Point(20, 184)));
        var txtOut = MakeInput(new Point(20, 202), new Size(414, 110));
        txtOut.ReadOnly = true;
        Panel.Controls.Add(txtOut);

        var lblTip = MakeTip(new Point(20, 316));
        Panel.Controls.Add(lblTip);

        var btnCopy = MakeButton("复制结果", Theme.Amber, Theme.AmberH, new Point(20, 340), new Size(200, 40), Color.Black);
        Panel.Controls.Add(btnCopy);
        Panel.Controls.Add(MakeBackButton(new Point(234, 340)));

        btnRun.Click += (s, e) =>
        {
            lblTip.Text = "";
            var input = txtIn.Text.Trim();
            if (input == "") { lblTip.Text = "请输入内容"; return; }
            try
            {
                txtOut.Text = ToolService.ConvertTimestamp(input, cmbMode.SelectedIndex);
            }
            catch
            {
                txtOut.Text = "";
                lblTip.Text = "输入格式有误，请检查";
            }
        };
        btnCopy.Click += (s, e) =>
        {
            if (txtOut.Text != "") { Clipboard.SetText(txtOut.Text); lblTip.Text = "已复制到剪贴板"; }
            else lblTip.Text = "结果为空，无可复制内容";
        };
    }
}
