using System.Drawing;

namespace Thaghr;

/// <summary>ثيم قراءة واحد. Gold = لون العناوين والإبراز، Accent = لون التحديد والأزرار الأساسية.
/// كل الأزواج مفحوصة بـ WCAG (انظر tests و REVIEW_REPORT): النص ≥ 11:1، الثانوي والعناوين ≥ 4.5:1.</summary>
public sealed record Palette(string Key, string Name, string Hint, bool IsDark,
    Color Bg, Color Sidebar, Color Card, Color Text, Color SubText, Color Gold, Color Accent, Color Border, Color Success)
{
    public Color CardHover => Mix(Card, Accent, 0.10);
    /// <summary>خلفية العنصر المحدد: لون التمييز بشفافية منخفضة فوق البطاقة (النص فوقه بلون Text دائماً)</summary>
    public Color Selection => Mix(Card, Accent, 0.14);
    public Color VerseBg => Mix(Card, Gold, 0.10);
    /// <summary>النص فوق زر ذهبي/مميز: الأبيض أو لون الخلفية، أيهما أعلى تبايناً</summary>
    public Color OnGold => Best(Gold);
    public Color OnAccent => Best(Accent);

    Color Best(Color on) => Contrast(Color.White, on) >= Contrast(Bg, on) ? Color.White : Bg;

    public static Color Mix(Color a, Color b, double t) =>
        Color.FromArgb((int)Math.Round(a.R + (b.R - a.R) * t), (int)Math.Round(a.G + (b.G - a.G) * t), (int)Math.Round(a.B + (b.B - a.B) * t));

    static double Lum(Color c)
    {
        static double Ch(int v) { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
        return 0.2126 * Ch(c.R) + 0.7152 * Ch(c.G) + 0.0722 * Ch(c.B);
    }

    /// <summary>نسبة التباين حسب WCAG 2.x</summary>
    public static double Contrast(Color a, Color b)
    {
        double x = Lum(a), y = Lum(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    static Color H(int rgb) => Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);

    // الذهبي في «رَقّ» صار #7F6128 بدلاً من #8A6A2E المقترح: الأصلي 4.34:1 على الخلفية (أقل من 4.5)
    public static readonly Palette[] All =
    {
        new("raqq",   "رَقّ",   "فاتح دافئ كالورق القديم", false,
            H(0xF4EEE1), H(0xEBE3D0), H(0xFBF7EE), H(0x2B2620), H(0x6B6153), H(0x7F6128), H(0x7F6128), H(0xE2D8C3), H(0x3F6B4E)),
        new("sakina", "سَكينة", "فاتح هادئ بلون المريمية", false,
            H(0xE8EEE7), H(0xDCE5DB), H(0xF3F6F1), H(0x1E2A22), H(0x55635A), H(0x3F6B4E), H(0x3F6B4E), H(0xD2DCD1), H(0x2F6B3F)),
        new("layl",   "ليل",    "داكن كحلي مع ذهبي مطفأ", true,
            H(0x0F1A2B), H(0x0B1422), H(0x16243A), H(0xEDEBE4), H(0xA9B4C2), H(0xC9A961), H(0xC9A961), H(0x24344D), H(0x9CCB98)),
        new("thaghr", "ثغر",    "داكن زيتوني، الافتراضي", true,
            H(0x14181A), H(0x0F1214), H(0x1C2224), H(0xE6E1D3), H(0x9FA79C), H(0xC9A961), H(0x7E9A6E), H(0x2A3234), H(0xA9C79A)),
    };

    public const string DefaultKey = "thaghr";
    public static Palette Get(string key) => All.FirstOrDefault(p => p.Key == key) ?? All.First(p => p.Key == DefaultKey);
}
