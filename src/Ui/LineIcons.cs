using System;
using System.Drawing;
using System.Drawing.Drawing2D;

enum LineIcon
{
    Prompt,
    Rocket,
    Folder,
    Play,
    Bolt,
    Code
}

// The family's icon style (DESIGN.md → App icon): one white line glyph on a dark rounded tile. Draws the tray icons
// and the choices in Settings; Prompt is the same drawing as assets\make-icon.ps1.
static class LineIcons
{
    public static readonly LineIcon[] All = (LineIcon[])Enum.GetValues(typeof(LineIcon));

    public static void DrawTile(Graphics graphics, LineIcon icon, RectangleF bounds)
    {
        float size = bounds.Width;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var tile = new SolidBrush(Color.FromArgb(48, 48, 48)))
        using (GraphicsPath path = Theme.RoundedRectangle(new RectangleF(bounds.X, bounds.Y, size - 1, size - 1), Math.Max(2f, size * 0.18f)))
        using (var pen = new Pen(Color.White, Math.Max(1.5f, size / 11f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            graphics.FillPath(tile, path);
            DrawGlyph(graphics, pen, icon, bounds);
        }
    }

    static void DrawGlyph(Graphics graphics, Pen pen, LineIcon icon, RectangleF b)
    {
        switch (icon)
        {
            case LineIcon.Rocket:
                graphics.DrawPolygon(pen, new[] { At(b, 0.5f, 0.16f), At(b, 0.62f, 0.34f), At(b, 0.62f, 0.64f), At(b, 0.38f, 0.64f), At(b, 0.38f, 0.34f) });
                graphics.DrawLines(pen, new[] { At(b, 0.38f, 0.5f), At(b, 0.26f, 0.64f), At(b, 0.26f, 0.74f), At(b, 0.38f, 0.64f) });
                graphics.DrawLines(pen, new[] { At(b, 0.62f, 0.5f), At(b, 0.74f, 0.64f), At(b, 0.74f, 0.74f), At(b, 0.62f, 0.64f) });
                graphics.DrawLine(pen, At(b, 0.5f, 0.74f), At(b, 0.5f, 0.84f));
                break;
            case LineIcon.Folder:
                graphics.DrawPolygon(pen, new[] { At(b, 0.2f, 0.72f), At(b, 0.2f, 0.28f), At(b, 0.42f, 0.28f), At(b, 0.49f, 0.36f), At(b, 0.8f, 0.36f), At(b, 0.8f, 0.72f) });
                break;
            case LineIcon.Play:
                graphics.DrawPolygon(pen, new[] { At(b, 0.34f, 0.24f), At(b, 0.76f, 0.5f), At(b, 0.34f, 0.76f) });
                break;
            case LineIcon.Bolt:
                graphics.DrawPolygon(pen, new[] { At(b, 0.58f, 0.16f), At(b, 0.32f, 0.54f), At(b, 0.5f, 0.54f), At(b, 0.42f, 0.84f), At(b, 0.68f, 0.46f), At(b, 0.5f, 0.46f) });
                break;
            case LineIcon.Code:
                graphics.DrawLines(pen, new[] { At(b, 0.36f, 0.3f), At(b, 0.18f, 0.5f), At(b, 0.36f, 0.7f) });
                graphics.DrawLines(pen, new[] { At(b, 0.64f, 0.3f), At(b, 0.82f, 0.5f), At(b, 0.64f, 0.7f) });
                graphics.DrawLine(pen, At(b, 0.56f, 0.24f), At(b, 0.44f, 0.76f));
                break;
            default:
                graphics.DrawLines(pen, new[] { At(b, 0.24f, 0.3f), At(b, 0.46f, 0.5f), At(b, 0.24f, 0.7f) });
                graphics.DrawLine(pen, At(b, 0.52f, 0.72f), At(b, 0.76f, 0.72f));
                break;
        }
    }

    static PointF At(RectangleF bounds, float x, float y)
    {
        return new PointF(bounds.X + bounds.Width * x, bounds.Y + bounds.Height * y);
    }
}
