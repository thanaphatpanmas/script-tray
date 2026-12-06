using System;
using System.Drawing;
using System.Windows.Forms;

// Clickable card used for tiles: draws the card background with hover/press states and leaves the content to a paint callback.
class CardButton : Control
{
    const int CornerRadius = 8;

    bool isHovered;
    bool isPressed;

    public CardButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Cursor = Theme.HandCursor;
        BackColor = Theme.Card;
        TabStop = true;
    }

    public event Action<Graphics, Rectangle> PaintContent;

    // Left click, Enter or Space (Click would also fire for the right button, which opens menus instead).
    public event Action Activated;

    public Color CurrentFill
    {
        get { return isPressed ? Theme.ControlPressed : isHovered ? Theme.CardHover : Theme.Card; }
    }

    // Child controls use the card's BackColor, so keep it in sync with the painted fill.
    void RefreshFill()
    {
        BackColor = CurrentFill;
        Invalidate(true);
    }

    protected override void OnMouseEnter(EventArgs e) { isHovered = true; RefreshFill(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { isHovered = false; isPressed = false; RefreshFill(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && IsActionPoint(e.Location))
        {
            isPressed = true;
            RefreshFill();
        }
        Focus();
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool wasPressed = isPressed;
        isPressed = false;
        RefreshFill();
        base.OnMouseUp(e);
        if (wasPressed && e.Button == MouseButtons.Left && IsActionPoint(e.Location)) RaiseActivated();
    }

    bool IsActionPoint(Point location)
    {
        if (!ClientRectangle.Contains(location)) return false;
        // Disabled child controls may pass mouse messages to the card.
        foreach (Control child in Controls)
            if (child.Visible && child.Bounds.Contains(location)) return false;
        return true;
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) RaiseActivated();
    }

    void RaiseActivated()
    {
        Action handler = Activated;
        if (handler != null) handler();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.Clear(Parent != null ? Parent.BackColor : Theme.Background);
        var bounds = new Rectangle(0, 0, Width, Height);
        Theme.FillRounded(graphics, bounds, DisplayScale.Scale(CornerRadius), CurrentFill, Theme.CardBorder);
        Action<Graphics, Rectangle> handler = PaintContent;
        if (handler != null) handler(graphics, bounds);
        if (Focused && ShowFocusCues)
            using (var pen = new Pen(Theme.Text, 1.5f))
            using (var path = Theme.RoundedRectangle(new RectangleF(1, 1, Width - 3, Height - 3), DisplayScale.Scale(CornerRadius)))
            {
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.DrawPath(pen, path);
            }
    }
}
