using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

// Base of the Scripts and Projects pages: a title and hint, then tiles for what the launcher lists. The list is read in
// the background (each read starts Node.js), so the window stays responsive while it loads.
abstract class LauncherPage : StackPanel
{
    const int TileMinimumWidth = 200;
    const int TileHeight = 96;

    readonly Label status;

    protected LauncherPage(string titleKey, string hintKey)
    {
        Padding = new Padding(DisplayScale.Scale(32), DisplayScale.Scale(24), DisplayScale.Scale(32), DisplayScale.Scale(32));
        MaxContentWidth = 900;
        Controls.Add(TextLabels.Title(Loc.T(titleKey)));
        Controls.Add(TextLabels.Note(Loc.T(hintKey)));
        status = TextLabels.Note(Loc.T("home.loading"));
        Controls.Add(status);
        IsLoading = true;
    }

    public bool IsLoading { get; private set; }

    protected void Load<T>(Func<T> read, Action<T> show)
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
            status.Visible = false;
            show(task.Result);
            PerformLayout();
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    protected void ShowEmpty()
    {
        ShowStatus(Loc.T("home.empty"), Theme.SecondaryText);
    }

    protected TileGrid AddTiles()
    {
        var tiles = new TileGrid(TileMinimumWidth, TileHeight) { Margin = new Padding(0, DisplayScale.Scale(8), 0, 0) };
        Controls.Add(tiles);
        return tiles;
    }

    protected static CardButton CreateTile(string title, Action run)
    {
        var tile = new CardButton { AccessibleName = title };
        tile.Activated += delegate { run(); };
        tile.PaintContent += (graphics, bounds) =>
        {
            int padding = DisplayScale.Scale(16);
            Theme.DrawGlyph(graphics, Glyphs.Play, 20f, new Rectangle(padding, padding, DisplayScale.Scale(28), DisplayScale.Scale(28)), Theme.Accent);
            int titleTop = padding + DisplayScale.Scale(40);
            TextRenderer.DrawText(graphics, title, Theme.BodyStrong, new Rectangle(padding, titleTop, bounds.Width - 2 * padding, DisplayScale.Scale(22)), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        return tile;
    }

    void ShowStatus(string text, Color color)
    {
        status.Text = text;
        status.ForeColor = color;
        status.Visible = true;
        PerformLayout();
    }
}
