using System.Globalization;

namespace Thaghr;

/// <summary>التاريخ الهجري بتقويم أم القرى المدمج في .NET (بلا إنترنت)، مع تعديل يدوي ±يوم</summary>
public static class Hijri
{
    static readonly UmAlQuraCalendar Cal = new();
    static readonly string[] Months =
    {
        "مُحَرَّم", "صَفَر", "رَبِيع الأوَّل", "رَبِيع الآخِر", "جُمادى الأولى", "جُمادى الآخِرة",
        "رَجَب", "شَعْبان", "رَمَضان", "شَوَّال", "ذو القَعْدة", "ذو الحِجَّة",
    };
    static readonly string[] Days = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };

    /// <summary>مثال: «الجمعة ٢٩ جُمادى الأولى ١٤٤٨ هـ»</summary>
    public static string Format(DateTime date, int adjust)
    {
        var d = date.Date.AddDays(adjust);
        // UmAlQuraCalendar يدعم ١٩٠٠–٢٠٧٧م؛ خارجه لا نعرض شيئاً بدلاً من الانهيار
        if (d < Cal.MinSupportedDateTime || d > Cal.MaxSupportedDateTime) return "";
        return $"{Days[(int)date.DayOfWeek]} {ArabicText.Num(Cal.GetDayOfMonth(d))} {Months[Cal.GetMonth(d) - 1]} {ArabicText.Num(Cal.GetYear(d))} هـ";
    }

    public static string Today => Format(DateTime.Today, Settings.HijriAdjust);

    /// <summary>الشهر واليوم الهجري (٠ خارج نطاق التقويم)</summary>
    public static (int Month, int Day) Parts(DateTime date, int adjust)
    {
        var d = date.Date.AddDays(adjust);
        if (d < Cal.MinSupportedDateTime || d > Cal.MaxSupportedDateTime) return (0, 0);
        return (Cal.GetMonth(d), Cal.GetDayOfMonth(d));
    }

    public static bool IsRamadan(DateTime date, int adjust) => Parts(date, adjust).Month == 9;
}
