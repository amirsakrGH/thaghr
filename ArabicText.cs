using System.Text;

namespace Thaghr;

/// <summary>أدوات النص العربي: إخفاء التشكيل عند العرض فقط (النص الأصلي في القاعدة لا يُمس) وتطبيع البحث</summary>
public static class ArabicText
{
    /// <summary>علامات التشكيل وعلامات المصحف فقط، لا حروف أبداً</summary>
    public static bool IsDiacritic(char ch) =>
        (ch >= '\u064B' && ch <= '\u0655')    // تنوين، فتحة، ضمة، كسرة، شدة، سكون، مدة وهمزة فوقية/تحتية
        || ch == '\u0670'                     // ألف خنجرية
        || (ch >= '\u06D6' && ch <= '\u06ED'); // علامات الوقف والضبط القرآنية

    public static string RemoveDiacritics(string s)
    {
        if (string.IsNullOrEmpty(s)) return s ?? "";
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s) if (!IsDiacritic(ch)) sb.Append(ch);
        return sb.ToString();
    }

    /// <summary>يحذف التشكيل خارج الآيات ﴿…﴾ فقط؛ والآيات أيضاً إن طُلب ذلك</summary>
    public static string RemoveDiacritics(string s, bool keepVerses)
    {
        if (!keepVerses) return RemoveDiacritics(s);
        if (string.IsNullOrEmpty(s)) return s ?? "";
        var sb = new StringBuilder(s.Length);
        bool inVerse = false;
        foreach (char ch in s)
        {
            if (ch == '﴿') inVerse = true;
            else if (ch == '﴾') inVerse = false;
            if (inVerse || !IsDiacritic(ch)) sb.Append(ch);
        }
        return sb.ToString();
    }

    /// <summary>النص كما يُعرض حسب إعداد «إظهار/إخفاء التشكيل»</summary>
    public static string Display(string s) =>
        Settings.ShowDiacritics ? s : RemoveDiacritics(s, keepVerses: !Settings.HideVerseDiacritics);

    /// <summary>للبحث: بلا تشكيل ولا تطويل، مع توحيد (أ إ آ ٱ ← ا)، (ة ← ه)، (ى ← ي)</summary>
    public static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s)
        {
            if (IsDiacritic(ch) || (ch >= '\u0656' && ch <= '\u065F') || ch == '\u0640') continue;
            sb.Append(ch switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                '\u0649' => '\u064A',
                'ة' => '\u0647',
                _ => char.ToLowerInvariant(ch),
            });
        }
        return sb.ToString();
    }

    /// <summary>عدد الكلمات ÷ ١٨٠ كلمة في الدقيقة (قراءة متأنية للعربية)، دقيقة على الأقل</summary>
    public static int ReadingMinutes(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0;
        int words = s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Max(1, (int)Math.Round(words / 180.0));
    }

    static readonly char[] Digits = { '\u0660', '\u0661', '\u0662', '\u0663', '\u0664', '\u0665', '\u0666', '\u0667', '\u0668', '\u0669' };
    /// <summary>أرقام عربية مشرقية للعرض</summary>
    public static string Num(long n) => new(n.ToString().Select(c => c is >= '0' and <= '9' ? Digits[c - '0'] : c).ToArray());
}
