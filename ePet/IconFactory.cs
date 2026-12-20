using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace EPet;

/// <summary>
/// The app/tray icon is the embedded <c>app.ico</c> (generated from pett.gif).
/// The runtime-drawn paw is only a fallback.
/// </summary>
public static class IconFactory
{
    public static Icon AppIcon()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/app.ico");
            var stream = System.Windows.Application.GetResourceStream(uri)?.Stream;
            if (stream != null)
            {
                using (stream) return new Icon(stream);
            }
        }
        catch
        {
            // Fall through.
        }

        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var icon = Icon.ExtractAssociatedIcon(path);
                if (icon != null) return icon;
            }
        }
        catch
        {
            // Fall through.
        }

        return Create();
    }

    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using var accent = new SolidBrush(Color.FromArgb(0x8B, 0x5C, 0xF6));
            graphics.FillEllipse(accent, 0, 0, 31, 31);

            using var white = new SolidBrush(Color.White);
            graphics.FillEllipse(white, 13, 15, 9, 8);
            graphics.FillEllipse(white, 6, 8, 6, 6);
            graphics.FillEllipse(white, 12, 5, 6, 6);
            graphics.FillEllipse(white, 19, 8, 6, 6);
            graphics.FillEllipse(white, 23, 14, 5, 5);
        }

        var handle = bitmap.GetHicon();
        using var temp = Icon.FromHandle(handle);
        return (Icon)temp.Clone();
    }
}
