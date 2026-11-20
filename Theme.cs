using System.Drawing.Drawing2D;

namespace GundiBatout;

/// <summary>الألوان والخطوط: كحلي ليلي + ذهبي مطفأ (الوضع الداكن افتراضي)</summary>
public static class Theme
{
    public static bool Dark = true;

    // ───── لوحة الألوان (المكان الوحيد للألوان في التطبيق) — كل الأزواج تحقق WCAG AA ≥ 4.5:1 ─────
    public static Color Bg        => Dark ? Color.FromArgb(13, 22, 38)   : Color.FromArgb(246, 244, 238);  // #0D1626 كحلي ليلي
    public static Color Sidebar   => Dark ? Color.FromArgb(9, 16, 29)    : Color.FromArgb(232, 228, 216);
    public static Color Card      => Dark ? Color.FromArgb(22, 34, 56)   : Color.FromArgb(255, 255, 255);  // #162238
    public static Color CardHover => Dark ? Color.FromArgb(30, 46, 74)   : Color.FromArgb(240, 236, 224);
    public static Color Text      => Dark ? Color.FromArgb(240, 236, 224) : Color.FromArgb(28, 36, 50);    // 15.3:1 / 14.2:1
    public static Color SubText   => Dark ? Color.FromArgb(150, 163, 184) : Color.FromArgb(88, 98, 112);   // ≥ 6.2:1 / ≥ 4.8:1
    /// <summary>الذهبي المطفأ؛ في الوضع الفاتح أغمق ليبقى مقروءاً كنص (5.8:1 بدلاً من 2.05:1)</summary>
    public static Color Gold      => Dark ? Color.FromArgb(201, 169, 97) : Color.FromArgb(120, 90, 28);
    public static Color OnGold    => Dark ? Navy : Color.White;             // النص فوق زر ذهبي
    public static Color Green     => Color.FromArgb(76, 107, 78);           // #4C6B4E أخضر عسكري هادئ
    public static Color GreenChip => Color.FromArgb(146, 197, 148);         // خلفية شريحة التصنيف المختارة (نصها Navy)
    public static Color Success   => Dark ? GreenChip : Color.FromArgb(52, 98, 56);  // «✓ مقروء»
    public static Color VerseBg   => Dark ? Color.FromArgb(28, 44, 70)   : Color.FromArgb(250, 243, 224);
    public static Color VerseText => Dark ? Color.FromArgb(246, 232, 190) : Text;
    public static readonly Color Navy = Color.FromArgb(13, 22, 38);

    // ───── الخط: Cairo مدمج داخل البرنامج (لا يحتاج تثبيتاً) ─────
    const string FontFamilyName = "Cairo";
    static readonly System.Drawing.Text.PrivateFontCollection _fonts = new();   // يبقى حياً طوال عمر التطبيق
    static FontFamily _family;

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
    }

    /// <summary>السلسلة: Cairo المدمج ← Segoe UI ← Tahoma (فلا تظهر مربعات أبداً)</summary>
    public static Font Font(float size, FontStyle style = FontStyle.Regular)
    {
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
    public static Icon AppIcon => _icon ??= new Icon(typeof(Theme).Assembly.GetManifestResourceStream("GundiBatout.app.ico"));
    public static Icon TrayIcon => new(AppIcon, SystemInformation.SmallIconSize);
}
