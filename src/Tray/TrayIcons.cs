using System;
using System.Drawing;
using System.Windows.Forms;

// Drawn at runtime at the exact tray size, so the exe needs no embedded .ico per icon; the user picks which one in Settings.
static class TrayIcons
{
    public static Icon Create(LineIcon icon)
    {
        int size = SystemInformation.SmallIconSize.Width;
        using (var bitmap = new Bitmap(size, size))
        {
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                LineIcons.DrawTile(graphics, icon, new RectangleF(0, 0, size, size));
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
