using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

sealed class ScriptsGuideForm : ThemedForm
{
    readonly StackPanel article = new StackPanel { Dock = DockStyle.Fill };
    readonly Font codeFont = Theme.PointFont("Consolas", 10f);

    public ScriptsGuideForm()
    {
        Text = Loc.T("settings.scriptsGuide");
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        ClientSize = new Size(DisplayScale.Scale(720), DisplayScale.Scale(540));
        MinimumSize = new Size(DisplayScale.Scale(480), DisplayScale.Scale(360));
        KeyPreview = true;
        article.AccessibleName = Text;
        article.Padding = new Padding(DisplayScale.Scale(24));
        Controls.Add(article);
        WriteArticle();
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData != Keys.Escape) return base.ProcessDialogKey(keyData);
        Close();
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) codeFont.Dispose();
    }

    void WriteArticle()
    {
        // This guide uses headings and fenced examples. Preserve the examples verbatim for copying.
        using (var input = new StreamReader(typeof(ScriptsGuideForm).Assembly.GetManifestResourceStream("ScriptsFolderGuide")))
        {
            StringBuilder code = null;
            int codeLines = 0;
            string line;
            while ((line = input.ReadLine()) != null)
            {
                if (line.StartsWith("```", StringComparison.Ordinal))
                {
                    if (code == null)
                    {
                        code = new StringBuilder();
                        codeLines = 0;
                    }
                    else
                    {
                        AddExample(code.ToString().TrimEnd('\r', '\n'), codeLines);
                        code = null;
                    }
                    continue;
                }
                if (code != null)
                {
                    code.AppendLine(line);
                    codeLines++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("# ", StringComparison.Ordinal) ||
                    line.StartsWith("> ", StringComparison.Ordinal)) continue;
                if (line.StartsWith("## ", StringComparison.Ordinal))
                    AddParagraph(line.Substring(3), Theme.Subtitle, 16);
                else if (line.StartsWith("### ", StringComparison.Ordinal))
                    AddParagraph(line.Substring(4), Theme.BodyStrong, 8);
                else
                    AddParagraph(line.Replace("**", "").Replace("`", ""), Theme.Body, 0);
            }
        }
    }

    void AddParagraph(string text, Font font, int topMargin)
    {
        article.Controls.Add(new WrappingLabel
        {
            Text = text,
            Font = font,
            ForeColor = Theme.Text,
            Margin = new Padding(0, DisplayScale.Scale(topMargin), 0, DisplayScale.Scale(8))
        });
    }

    void AddExample(string code, int lines)
    {
        var example = new TextBox
        {
            Text = code,
            Font = codeFont,
            ForeColor = Theme.Text,
            BackColor = Theme.Card,
            ReadOnly = true,
            Multiline = true,
            WordWrap = false,
            ScrollBars = ScrollBars.Horizontal,
            Height = lines * codeFont.Height + SystemInformation.HorizontalScrollBarHeight + DisplayScale.Scale(8),
            Margin = new Padding(0, 0, 0, DisplayScale.Scale(12))
        };
        if (Theme.IsDark)
            example.HandleCreated += delegate { NativeMethods.SetWindowTheme(example.Handle, "DarkMode_Explorer", null); };
        article.Controls.Add(example);
    }
}
