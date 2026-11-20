using System.Drawing.Drawing2D;

namespace Thaghr;

/// <summary>الألوان والخطوط: كحلي ليلي + ذهبي مطفأ (الوضع الداكن افتراضي)</summary>
public static class Theme
{
    /// <summary>الثيم الحالي؛ الألوان نفسها في Palettes.cs (المكان الوحيد للألوان في التطبيق)</summary>
    public static Palette P = Palette.Get(Palette.DefaultKey);
    public static bool Dark => P.IsDark;

    public static Color Bg        => P.Bg;
    public static Color Sidebar   => P.Sidebar;
    public static Color Card      => P.Card;
    public static Color CardHover => P.CardHover;
    public static Color Text      => P.Text;
    public static Color SubText   => P.SubText;
    public static Color Gold      => P.Gold;
    public static Color OnGold    => P.OnGold;
    public static Color Accent    => P.Accent;
    public static Color OnAccent  => P.OnAccent;
    public static Color Selection => P.Selection;
    public static Color Border    => P.Border;
    public static Color Success   => P.Success;
    public static Color VerseBg   => P.VerseBg;
    public static Color VerseText => P.Text;

    // ───── الخط: Cairo مدمج داخل البرنامج (لا يحتاج تثبيتاً) ─────
    const string FontFamilyName = "Cairo";
    static readonly System.Drawing.Text.PrivateFontCollection _fonts = new();   // يبقى حياً طوال عمر التطبيق
    static FontFamily _family, _amiri;

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, out uint pcFonts);

    /// <summary>تحميل Cairo من الموارد المدمجة: لـ GDI+ (PrivateFontCollection) ولـ GDI (TextRenderer) معاً</summary>
    public static void LoadFonts()
    {
        var asm = typeof(Theme).Assembly;
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.EndsWith(".ttf")))
        {
            try
            {
                using var st = asm.GetManifestResourceStream(name);
                var data = new byte[st.Length];
                st.ReadExactly(data);
                // الذاكرة تبقى محجوزة عمداً طوال عمر التطبيق (الخط يُقرأ منها)
                IntPtr mem = System.Runtime.InteropServices.Marshal.AllocCoTaskMem(data.Length);
                System.Runtime.InteropServices.Marshal.Copy(data, 0, mem, data.Length);
                _fonts.AddMemoryFont(mem, data.Length);
                AddFontMemResourceEx(mem, (uint)data.Length, IntPtr.Zero, out _);
            }
            catch (Exception ex) { Log.Error("Font " + name, ex); }
        }
        _family = _fonts.Families.FirstOrDefault(f => f.Name == FontFamilyName);
        _amiri = _fonts.Families.FirstOrDefault(f => f.Name == "Amiri");
    }

    /// <summary>خط القراءة الطويلة: Cairo أو Amiri حسب الإعدادات (Amiri يُكبَّر قليلاً لأن حروفه أصغر بصرياً)</summary>
    public static Font ReadingFont(float size, FontStyle style = FontStyle.Regular) =>
        Settings.ReadingFont == "amiri" ? QuranFont(size, style) : Font(size, style);

    /// <summary>الآيات بخط نسخي (Amiri) فيه علامات المصحف (۝ ۖ ۚ) التي لا يحويها Cairo</summary>
    public static Font QuranFont(float size, FontStyle style = FontStyle.Regular) =>
        _amiri != null ? new Font(_amiri, size * 1.15f * Scale, style, GraphicsUnit.Point) : Font(size, style);

    /// <summary>السلسلة: Cairo المدمج ← Segoe UI ← Tahoma (فلا تظهر مربعات أبداً)</summary>
    /// <summary>مقياس خط الواجهة من الإعدادات (٠٫٩ – ١٫٤)</summary>
    public static float Scale = 1f;

    public static Font Font(float size, FontStyle style = FontStyle.Regular)
    {
        size *= Scale;
        if (_family != null) return new Font(_family, size, style, GraphicsUnit.Point);
        foreach (var n in new[] { "Segoe UI", "Tahoma" })
        {
            var f = new Font(n, size, style, GraphicsUnit.Point);
            if (f.Name == n) return f;
            f.Dispose();
        }
        return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Point);
    }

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

    static Icon _icon;
    /// <summary>أيقونة التطبيق متعددة المقاسات (16–256) مدمجة في البرنامج</summary>
    public static Icon AppIcon => _icon ??= new Icon(typeof(Theme).Assembly.GetManifestResourceStream("Thaghr.app.ico"));
    public static Icon TrayIcon => new(AppIcon, SystemInformation.SmallIconSize);
}
