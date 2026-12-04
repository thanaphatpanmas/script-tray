using System;
using System.Drawing;
using System.Windows.Forms;

// A row of the family's line icons to choose a tray icon from. Click a cell, or use the arrow keys once it has focus.
class IconPicker : Control
{
    const int CellSize = 36;
    const int Gap = 4;
    const int IconSize = 24;
    const int CornerRadius = 4;

    LineIcon selected;
    int hoveredIndex = -1;

    public IconPicker()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Theme.HandCursor;
        BackColor = Theme.Card;
        int count = LineIcons.All.Length;
        Size = new Size(count * DisplayScale.Scale(CellSize) + (count - 1) * DisplayScale.Scale(Gap), DisplayScale.Scale(CellSize));
    }

    public event Action SelectionChanged;

    public LineIcon Selected
    {
        get { return selected; }
        set { selected = value; Invalidate(); }
    }

    Rectangle CellBounds(int index)
    {
        int cell = DisplayScale.Scale(CellSize);
        return new Rectangle(index * (cell + DisplayScale.Scale(Gap)), 0, cell, cell);
    }

    int IndexAt(Point point)
    {
        for (int index = 0; index < LineIcons.All.Length; index++)
            if (CellBounds(index).Contains(point)) return index;
        return -1;
    }

    void Choose(int index)
    {
        if (index < 0 || index >= LineIcons.All.Length || LineIcons.All[index] == selected) return;
        Selected = LineIcons.All[index];
        Action handler = SelectionChanged;
        if (handler != null) handler();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexAt(e.Location);
        if (index == hoveredIndex) return;
        hoveredIndex = index;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { hoveredIndex = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Focus();
        if (e.Button == MouseButtons.Left) Choose(IndexAt(e.Location));
    }

    protected override bool IsInputKey(Keys keyData)
    {
        return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int index = Array.IndexOf(LineIcons.All, selected);
        if (e.KeyCode == Keys.Left) Choose(index - 1);
        if (e.KeyCode == Keys.Right) Choose(index + 1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.Clear(Parent != null ? Parent.BackColor : Theme.Card);
        int iconSize = DisplayScale.Scale(IconSize);
        for (int index = 0; index < LineIcons.All.Length; index++)
        {
            Rectangle cell = CellBounds(index);
            bool isSelected = LineIcons.All[index] == selected;
            if (isSelected || index == hoveredIndex)
                Theme.FillRounded(graphics, cell, DisplayScale.Scale(CornerRadius), Theme.SubtleHover, Color.Transparent);
            if (isSelected)
                using (var pen = new Pen(Focused && ShowFocusCues ? Theme.Text : Theme.Accent, DisplayScale.Scale(2)))
                using (var path = Theme.RoundedRectangle(new RectangleF(cell.X + 1, cell.Y + 1, cell.Width - 3, cell.Height - 3), DisplayScale.Scale(CornerRadius)))
                    graphics.DrawPath(pen, path);
            var iconBounds = new RectangleF(cell.X + (cell.Width - iconSize) / 2f, cell.Y + (cell.Height - iconSize) / 2f, iconSize, iconSize);
            LineIcons.DrawTile(graphics, LineIcons.All[index], iconBounds);
        }
    }
}
