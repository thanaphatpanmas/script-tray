using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

// Base of the Scripts, Projects and project pages: a title and hint, a search box, then the entries the launcher lists
// as tiles. The list is read in the background (each read starts Node.js); typing in the search box only filters it.
abstract class LauncherPage : StackPanel
{
    readonly TextBox searchBox = new TextBox();
    readonly Label status;
    string[] entries = new string[0];
    Control results;

    protected LauncherPage(string title, string hint, string searchCue, Control header, Control options = null)
    {
        Padding = new Padding(DisplayScale.Scale(32), DisplayScale.Scale(24), DisplayScale.Scale(32), DisplayScale.Scale(32));
        MaxContentWidth = 900;
        if (header != null) Controls.Add(header);
        Controls.Add(TextLabels.Title(title));
        Controls.Add(TextLabels.Note(hint));
        if (options != null) Controls.Add(options);

        var searchFrame = new InputFrame(searchBox) { Margin = new Padding(0, 0, 0, DisplayScale.Scale(12)) };
        searchBox.HandleCreated += delegate { NativeMethods.SendMessage(searchBox.Handle, NativeMethods.EmSetCueBanner, (IntPtr)1, searchCue); };
        searchBox.TextChanged += delegate { ShowResults(); };
        Controls.Add(searchFrame);

        status = TextLabels.Note(Loc.T("home.loading"));
        Controls.Add(status);
        IsLoading = true;
    }

    public bool IsLoading { get; private set; }

    public string SearchText
    {
        get { return searchBox.Text; }
        set { searchBox.Text = value; }
    }

    // Case-insensitive, anywhere in the entry; blank shows everything.
    public static string[] Filter(string[] entries, string search)
    {
        string text = search.Trim();
        if (text.Length == 0) return entries;
        return entries.Where(entry => entry.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0).ToArray();
    }

    public void FocusSearch()
    {
        searchBox.Focus();
    }

    protected abstract Control CreateResults(string[] matches);

    protected void Load(Func<string[]> read, Action loaded = null)
    {
        Task.Factory.StartNew(read).ContinueWith(task =>
        {
            if (IsDisposed) return;
            IsLoading = false;
            if (task.IsFaulted)
            {
                ShowStatus(task.Exception.GetBaseException().Message, Theme.Danger);
                return;
            }
            entries = task.Result;
            if (loaded != null) loaded();
            ShowResults();
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    protected void ShowResults()
    {
        if (IsLoading) return;
        if (results != null)
        {
            Controls.Remove(results);
            results.Dispose();
            results = null;
        }
        string[] matches = Filter(entries, searchBox.Text);
        if (entries.Length == 0)
        {
            ShowStatus(Loc.T("home.empty"), Theme.SecondaryText);
            return;
        }
        if (matches.Length == 0)
        {
            ShowStatus(string.Format(Loc.T("home.noMatches"), searchBox.Text.Trim()), Theme.SecondaryText);
            return;
        }
        status.Visible = false;
        results = CreateResults(matches);
        Controls.Add(results);
        PerformLayout();
    }

    protected void ShowStatus(string text, Color color)
    {
        status.Text = text;
        status.ForeColor = color;
        status.Visible = true;
        PerformLayout();
    }

    // An action tile (DESIGN.md → Tiles): 20 pt icon in Accent, title in BodyStrong.
    protected static CardButton CreateActionTile(string title, string glyph, Action activate)
    {
        var tile = new CardButton { AccessibleName = title };
        tile.Activated += delegate { activate(); };
        tile.PaintContent += (graphics, bounds) =>
        {
            int padding = DisplayScale.Scale(16);
            Theme.DrawGlyph(graphics, glyph, 20f, new Rectangle(padding, padding, DisplayScale.Scale(28), DisplayScale.Scale(28)), Theme.Accent);
            int titleTop = padding + DisplayScale.Scale(40);
            TextRenderer.DrawText(graphics, title, Theme.BodyStrong, new Rectangle(padding, titleTop, bounds.Width - 2 * padding, DisplayScale.Scale(22)), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        return tile;
    }

    protected CardButton CreateAdminTile(string title, Action run, bool isChecked, bool enabled, Action<bool> save)
    {
        var tile = CreateActionTile(title, Glyphs.Play, run);
        var toggle = new TileAdminSwitch
        {
            Checked = isChecked,
            Enabled = enabled,
            AccessibleName = string.Format(Loc.T("home.scriptAdmin"), title),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        int padding = DisplayScale.Scale(12);
        toggle.Location = new Point(tile.Width - toggle.Width - padding, padding);
        tile.Controls.Add(toggle);
        toggle.CheckedChanged += delegate
        {
            if (toggle.Checked == isChecked) return;
            try
            {
                save(toggle.Checked);
                isChecked = toggle.Checked;
            }
            catch (InvalidOperationException error)
            {
                toggle.Checked = isChecked;
                ShowStatus(error.Message, Theme.Danger);
            }
        };
        return tile;
    }

    sealed class TileAdminSwitch : ToggleSwitch
    {
        readonly int iconWidth = DisplayScale.Scale(20);

        public TileAdminSwitch()
        {
            Width += iconWidth;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Theme.DrawGlyph(e.Graphics, Glyphs.Shield, 12f, new Rectangle(0, 0, iconWidth, Height),
                Enabled ? Theme.SecondaryText : Theme.DisabledText);
        }
    }

    internal static SettingCard CreateAllScriptsAdminCard(IHomeHost host, ToggleSwitch toggle)
    {
        toggle.AccessibleName = Loc.T("home.allScriptsAdmin");
        toggle.Checked = host.Settings.AllScriptsAsAdministrator;
        toggle.Enabled = !host.Settings.RunAsAdministrator;
        toggle.CheckedChanged += delegate
        {
            if (toggle.Checked != host.Settings.AllScriptsAsAdministrator)
                toggle.Checked = host.SetAllScriptsAsAdministrator(toggle.Checked);
        };
        return new SettingCard(Glyphs.Shield, Loc.T("home.allScriptsAdmin"),
            Loc.T(host.Settings.RunAsAdministrator ? "local.adminAppEnabled" : "home.allScriptsAdminHint"), toggle);
    }

    // A compact tile that opens something: icon, title and a chevron on one line, so long lists stay short.
    protected static CardButton CreateOpenTile(string title, string glyph, Action activate)
    {
        var tile = new CardButton { AccessibleName = title };
        tile.Activated += delegate { activate(); };
        tile.PaintContent += (graphics, bounds) =>
        {
            int padding = DisplayScale.Scale(16);
            int glyphSize = DisplayScale.Scale(24);
            Theme.DrawGlyph(graphics, glyph, 14f, new Rectangle(padding, 0, glyphSize, bounds.Height), Theme.Accent);
            Theme.DrawGlyph(graphics, Glyphs.ChevronRight, 10f, new Rectangle(bounds.Width - padding - glyphSize, 0, glyphSize, bounds.Height), Theme.SecondaryText);
            int textLeft = padding + glyphSize + DisplayScale.Scale(12);
            TextRenderer.DrawText(graphics, title, Theme.BodyStrong, new Rectangle(textLeft, 0, bounds.Width - textLeft - padding - glyphSize, bounds.Height), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        return tile;
    }
}
