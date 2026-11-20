using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GundiBatout;

/// <summary>الألوان والخطوط: كحلي ليلي + ذهبي مطفأ (الوضع الداكن افتراضي)</summary>
public static class Theme
{
    public static bool Dark = true;

    public static Color Bg        => Dark ? Color.FromArgb(13, 22, 38)  : Color.FromArgb(246, 244, 238);
    public static Color Sidebar   => Dark ? Color.FromArgb(9, 16, 29)   : Color.FromArgb(232, 228, 216);
    public static Color Card      => Dark ? Color.FromArgb(22, 34, 56)  : Color.FromArgb(255, 255, 255);
    public static Color CardHover => Dark ? Color.FromArgb(30, 46, 74)  : Color.FromArgb(240, 236, 224);
    public static Color Text      => Dark ? Color.FromArgb(240, 236, 224) : Color.FromArgb(28, 36, 50);
    public static Color SubText   => Dark ? Color.FromArgb(150, 163, 184) : Color.FromArgb(100, 110, 125);
    public static Color Gold      => Color.FromArgb(201, 169, 97);
    public static Color Green     => Color.FromArgb(76, 107, 78);

    static string _family;
    static string Family
    {
        get
        {
            if (_family != null) return _family;
            using var fonts = new InstalledFontCollection();
            var names = fonts.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var n in new[] { "Cairo", "Dubai", "Tajawal", "Segoe UI" })
                if (names.Contains(n)) return _family = n;
            return _family = "Segoe UI";
        }
    }

    public static Font Font(float size, FontStyle style = FontStyle.Regular) => new(Family, size, style, GraphicsUnit.Point);

    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>أيقونة التطبيق تُرسم برمجياً (درع ذهبي على كحلي) فلا حاجة لملف خارجي</summary>
    public static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var bg = new SolidBrush(Color.FromArgb(13, 22, 38));
            g.FillEllipse(bg, 0, 0, 31, 31);
            using var shield = new GraphicsPath();
            shield.AddLine(16, 5, 25, 8);
            shield.AddLine(25, 8, 25, 16);
            shield.AddBezier(25, 16, 25, 22, 20, 25, 16, 27);
            shield.AddBezier(16, 27, 12, 25, 7, 22, 7, 16);
            shield.AddLine(7, 16, 7, 8);
            shield.CloseFigure();
            using var gold = new SolidBrush(Color.FromArgb(201, 169, 97));
            g.FillPath(gold, shield);
            using var star = new SolidBrush(Color.FromArgb(13, 22, 38));
            g.FillEllipse(star, 12, 11, 8, 8);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
