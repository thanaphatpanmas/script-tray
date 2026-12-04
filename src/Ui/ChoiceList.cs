using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// A themed list of text rows to choose from, like the list in Shortcuts' "Choose from List": the row under the pointer or
// the keyboard is highlighted, and with ShowsChecks each row has a check box. Owner-drawn on a ListBox, so long lists
// scroll and only the visible rows are painted.
class ChoiceList : ListBox
{
    const int RowHeight = 36;
    const int RowPadding = 12;
    const int CheckSize = 18;

    readonly HashSet<string> checkedItems = new HashSet<string>();

    public ChoiceList()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = DisplayScale.Scale(RowHeight);
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        Cursor = Theme.HandCursor;
    }

    public bool ShowsChecks { get; set; }

    public HashSet<string> CheckedItems { get { return checkedItems; } }
    public Func<object, string> KeyForItem { get; set; }

    public void ToggleChecked(int index)
    {
        string item = ItemKey(Items[index]);
        if (!checkedItems.Remove(item)) checkedItems.Add(item);
        Invalidate(GetItemRectangle(index));
    }

    string ItemKey(object item)
    {
        return KeyForItem == null ? item.ToString() : KeyForItem(item);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.SetWindowTheme(Handle, Theme.IsDark ? "DarkMode_Explorer" : "Explorer", null); // scroll bar in the theme
    }

    // Follows the pointer, as a menu does.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexFromPoint(e.Location);
        if (index >= 0 && index != SelectedIndex) SelectedIndex = index;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count) return;
        Graphics graphics = e.Graphics;
        Rectangle row = e.Bounds;
        using (var background = new SolidBrush(BackColor))
            graphics.FillRectangle(background, row);
        if ((e.State & DrawItemState.Selected) != 0)
        {
            int inset = DisplayScale.Scale(2);
            Theme.FillRounded(graphics, new Rectangle(row.X + inset, row.Y + inset, row.Width - 2 * inset, row.Height - 2 * inset), DisplayScale.Scale(4), Theme.SubtleHover, Color.Empty);
        }

        object item = Items[e.Index];
        int textLeft = row.X + DisplayScale.Scale(RowPadding);
        if (ShowsChecks)
        {
            int size = DisplayScale.Scale(CheckSize);
            var box = new Rectangle(textLeft, row.Y + (row.Height - size) / 2, size, size);
            if (checkedItems.Contains(ItemKey(item)))
            {
                Theme.FillRounded(graphics, box, DisplayScale.Scale(4), Theme.Accent, Theme.Accent);
                Theme.DrawGlyph(graphics, Glyphs.CheckMark, 9f, box, Theme.OnAccent);
            }
            else
            {
                Theme.FillRounded(graphics, box, DisplayScale.Scale(4), Theme.Input, Theme.SecondaryText);
            }
            textLeft = box.Right + DisplayScale.Scale(RowPadding);
        }
        TextRenderer.DrawText(graphics, item.ToString(), Font, new Rectangle(textLeft, row.Y, row.Right - textLeft - DisplayScale.Scale(RowPadding), row.Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
