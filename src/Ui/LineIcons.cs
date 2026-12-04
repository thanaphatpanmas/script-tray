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

    static readonly Color TileColor = Color.FromArgb(48, 48, 48);

    public static void DrawTile(Graphics graphics, LineIcon icon, RectangleF bounds)
    {
        float size = bounds.Width;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var tile = new SolidBrush(TileColor))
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
                DrawRocket(graphics, b);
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

    // Solid rather than a line, at the author's request: an outline rocket is a blur at tray sizes (16–24 px). Drawn
    // pointing up, then turned 45° to fly up and to the right; the window is cut out in the tile's colour.
    static void DrawRocket(Graphics graphics, RectangleF b)
    {
        GraphicsState state = graphics.Save();
        PointF centre = At(b, 0.5f, 0.5f);
        graphics.TranslateTransform(centre.X, centre.Y);
        graphics.RotateTransform(45);
        graphics.TranslateTransform(-centre.X, -centre.Y);
        using (var white = new SolidBrush(Color.White))
        using (var window = new SolidBrush(TileColor))
        using (var rocket = new GraphicsPath(FillMode.Winding))
        {
            rocket.AddBezier(At(b, 0.5f, 0.12f), At(b, 0.64f, 0.24f), At(b, 0.63f, 0.46f), At(b, 0.6f, 0.62f));
            rocket.AddLine(At(b, 0.6f, 0.62f), At(b, 0.4f, 0.62f));
            rocket.AddBezier(At(b, 0.4f, 0.62f), At(b, 0.37f, 0.46f), At(b, 0.36f, 0.24f), At(b, 0.5f, 0.12f));
            rocket.CloseFigure();
            rocket.AddPolygon(new[] { At(b, 0.39f, 0.46f), At(b, 0.28f, 0.58f), At(b, 0.28f, 0.7f), At(b, 0.41f, 0.62f) });
            rocket.AddPolygon(new[] { At(b, 0.61f, 0.46f), At(b, 0.72f, 0.58f), At(b, 0.72f, 0.7f), At(b, 0.59f, 0.62f) });
            rocket.AddPolygon(new[] { At(b, 0.43f, 0.68f), At(b, 0.57f, 0.68f), At(b, 0.5f, 0.86f) });
            graphics.FillPath(white, rocket);
            float radius = b.Width * 0.075f;
            PointF middle = At(b, 0.5f, 0.38f);
            graphics.FillEllipse(window, middle.X - radius, middle.Y - radius, 2 * radius, 2 * radius);
        }
        graphics.Restore(state);
    }

    static PointF At(RectangleF bounds, float x, float y)
    {
        return new PointF(bounds.X + bounds.Width * x, bounds.Y + bounds.Height * y);
    }
}
