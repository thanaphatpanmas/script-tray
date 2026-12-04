using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Drawn at runtime at the exact tray size, so the exe needs no embedded .ico per icon. Same tile and line style as
// assets\make-icon.ps1: Script Runner is the app icon's prompt ">_", Project Launcher a folder.
static class TrayIcons
{
    public static Icon CreateScripts()
    {
        return Draw(delegate(Graphics graphics, Pen pen, int size)
        {
            graphics.DrawLines(pen, new[] { Point(size, 0.24f, 0.3f), Point(size, 0.46f, 0.5f), Point(size, 0.24f, 0.7f) });
            graphics.DrawLine(pen, Point(size, 0.52f, 0.72f), Point(size, 0.76f, 0.72f));
        });
    }

    public static Icon CreateProjects()
    {
        return Draw(delegate(Graphics graphics, Pen pen, int size)
        {
            graphics.DrawPolygon(pen, new[]
            {
                Point(size, 0.2f, 0.72f), Point(size, 0.2f, 0.28f), Point(size, 0.42f, 0.28f),
                Point(size, 0.49f, 0.36f), Point(size, 0.8f, 0.36f), Point(size, 0.8f, 0.72f)
            });
        });
    }

    static PointF Point(int size, float x, float y)
    {
        return new PointF(size * x, size * y);
    }

    static Icon Draw(Action<Graphics, Pen, int> paintGlyph)
    {
        int size = SystemInformation.SmallIconSize.Width;
        using (var bitmap = new Bitmap(size, size))
        {
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (var tile = new SolidBrush(Color.FromArgb(48, 48, 48)))
            using (GraphicsPath path = Theme.RoundedRectangle(new RectangleF(0, 0, size - 1, size - 1), Math.Max(2f, size * 0.18f)))
            using (var pen = new Pen(Color.White, Math.Max(1.5f, size / 11f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);
                graphics.FillPath(tile, path);
                paintGlyph(graphics, pen, size);
            }
            IntPtr handle = bitmap.GetHicon();
            try
            {
                return (Icon)Icon.FromHandle(handle).Clone();
            }
            finally
            {
                NativeMethods.DestroyIcon(handle);
            }
        }
    }
}
