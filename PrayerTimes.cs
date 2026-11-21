namespace Thaghr;

public record City(string Key, string Name, string Country, double Lat, double Lon, string TzId);

public record CalcMethod(string Key, string Name, double Fajr, double Isha, int IshaMinutes = 0);

/// <summary>
/// حساب مواقيت الصلاة فلكياً بلا إنترنت (الخوارزمية المعيارية لموقع الشمس، كما في PrayTimes.org).
/// المدخلات: التاريخ، خط العرض والطول، فرق التوقيت. الدقة المتوقعة ±١ دقيقة مقارنةً بالجداول الرسمية.
/// </summary>
public static class PrayerTimes
{
    public static readonly string[] Names = { "الفجر", "الشروق", "الظهر", "العصر", "المغرب", "العشاء" };

    public static readonly CalcMethod[] Methods =
    {
        new("egypt",     "الهيئة المصرية العامة للمساحة", 19.5, 17.5),
        new("ummalqura", "أم القرى (مكة المكرمة)",        18.5, 0, 90),   // في رمضان تصير ١٢٠ دقيقة رسمياً (لا يُطبَّق تلقائياً)
        new("mwl",       "رابطة العالم الإسلامي",          18,   17),
        new("karachi",   "جامعة العلوم الإسلامية بكراتشي", 18,   18),
        new("isna",      "الجمعية الإسلامية لأمريكا الشمالية", 15, 15),
    };

    public static CalcMethod Method(string key) => Methods.FirstOrDefault(m => m.Key == key) ?? Methods[0];

    // ───── المدن (إحداثيات المراكز الإدارية؛ المنطقة الزمنية بمعرّف ويندوز فيُحسب التوقيت الصيفي تلقائياً) ─────
    const string EG = "Egypt Standard Time";
    public static readonly City[] Cities =
    {
        new("cairo", "القاهرة", "مصر", 30.0444, 31.2357, EG), new("giza", "الجيزة", "مصر", 30.0131, 31.2089, EG),
        new("alex", "الإسكندرية", "مصر", 31.2001, 29.9187, EG), new("portsaid", "بورسعيد", "مصر", 31.2653, 32.3019, EG),
        new("suez", "السويس", "مصر", 29.9668, 32.5498, EG), new("ismailia", "الإسماعيلية", "مصر", 30.5965, 32.2715, EG),
        new("damietta", "دمياط", "مصر", 31.4165, 31.8133, EG), new("mansoura", "المنصورة", "مصر", 31.0409, 31.3785, EG),
        new("tanta", "طنطا", "مصر", 30.7865, 31.0004, EG), new("zagazig", "الزقازيق", "مصر", 30.5877, 31.5020, EG),
        new("shebin", "شبين الكوم", "مصر", 30.5590, 31.0101, EG), new("banha", "بنها", "مصر", 30.4660, 31.1858, EG),
        new("kafrsheikh", "كفر الشيخ", "مصر", 31.1107, 30.9388, EG), new("damanhur", "دمنهور", "مصر", 31.0341, 30.4682, EG),
        new("fayoum", "الفيوم", "مصر", 29.3084, 30.8428, EG), new("benisuef", "بني سويف", "مصر", 29.0661, 31.0994, EG),
        new("minya", "المنيا", "مصر", 28.1099, 30.7503, EG), new("asyut", "أسيوط", "مصر", 27.1783, 31.1859, EG),
        new("sohag", "سوهاج", "مصر", 26.5591, 31.6948, EG), new("qena", "قنا", "مصر", 26.1551, 32.7160, EG),
        new("luxor", "الأقصر", "مصر", 25.6872, 32.6396, EG), new("aswan", "أسوان", "مصر", 24.0889, 32.8998, EG),
        new("hurghada", "الغردقة", "مصر", 27.2579, 33.8116, EG), new("matruh", "مرسى مطروح", "مصر", 31.3543, 27.2373, EG),
        new("arish", "العريش", "مصر", 31.1316, 33.7984, EG), new("sharm", "شرم الشيخ", "مصر", 27.9158, 34.3300, EG),
        new("kharga", "الخارجة", "مصر", 25.4390, 30.5586, EG),

        new("makkah", "مكة المكرمة", "السعودية", 21.4225, 39.8262, "Arab Standard Time"),
        new("madinah", "المدينة المنورة", "السعودية", 24.4686, 39.6142, "Arab Standard Time"),
        new("riyadh", "الرياض", "السعودية", 24.7136, 46.6753, "Arab Standard Time"),
        new("jeddah", "جدة", "السعودية", 21.4858, 39.1925, "Arab Standard Time"),
        new("dammam", "الدمام", "السعودية", 26.4207, 50.0888, "Arab Standard Time"),
        new("kuwait", "الكويت", "الكويت", 29.3759, 47.9774, "Arab Standard Time"),
        new("doha", "الدوحة", "قطر", 25.2854, 51.5310, "Arab Standard Time"),
        new("manama", "المنامة", "البحرين", 26.2285, 50.5860, "Arab Standard Time"),
        new("dubai", "دبي", "الإمارات", 25.2048, 55.2708, "Arabian Standard Time"),
        new("abudhabi", "أبوظبي", "الإمارات", 24.4539, 54.3773, "Arabian Standard Time"),
        new("muscat", "مسقط", "عُمان", 23.5880, 58.3829, "Arabian Standard Time"),
        new("sanaa", "صنعاء", "اليمن", 15.3694, 44.1910, "Arab Standard Time"),
        new("amman", "عمّان", "الأردن", 31.9454, 35.9284, "Jordan Standard Time"),
        new("quds", "القدس", "فلسطين", 31.7683, 35.2137, "West Bank Standard Time"),
        new("gaza", "غزة", "فلسطين", 31.5017, 34.4668, "West Bank Standard Time"),
        new("damascus", "دمشق", "سوريا", 33.5138, 36.2765, "Syria Standard Time"),
        new("beirut", "بيروت", "لبنان", 33.8938, 35.5018, "Middle East Standard Time"),
        new("baghdad", "بغداد", "العراق", 33.3152, 44.3661, "Arabic Standard Time"),
        new("khartoum", "الخرطوم", "السودان", 15.5007, 32.5599, "Sudan Standard Time"),
        new("tripoli", "طرابلس", "ليبيا", 32.8872, 13.1913, "Libya Standard Time"),
        new("tunis", "تونس", "تونس", 36.8065, 10.1815, "W. Central Africa Standard Time"),
        new("algiers", "الجزائر", "الجزائر", 36.7538, 3.0588, "W. Central Africa Standard Time"),
        new("rabat", "الرباط", "المغرب", 34.0209, -6.8416, "Morocco Standard Time"),
        new("nouakchott", "نواكشوط", "موريتانيا", 18.0735, -15.9582, "Greenwich Standard Time"),
    };

    public const string ManualKey = "manual";

    /// <summary>فرق التوقيت عن UTC (بالساعات) لمدينة في تاريخ معيّن، مع التوقيت الصيفي إن وُجد</summary>
    public static double UtcOffset(string tzId, DateTime date, double fallback)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(tzId);
            return tz.GetUtcOffset(new DateTime(date.Year, date.Month, date.Day, 12, 0, 0, DateTimeKind.Unspecified)).TotalHours;
        }
        catch { return fallback; }
    }

    /// <summary>المواقيت الستة (بتوقيت المدينة المحلي) مقرَّبة لأقرب دقيقة</summary>
    public static DateTime[] Compute(DateTime date, double lat, double lon, double tz, CalcMethod m, bool hanafi, int[] adjust = null)
    {
        double jd = Julian(date.Year, date.Month, date.Day) - lon / (15 * 24.0);

        // تقدير أولي ثم تكرار واحد بموقع الشمس في الوقت التقريبي
        double[] t = { 5, 6, 12, 13, 18, 18 };
        for (int iter = 0; iter < 2; iter++)
        {
            double fajr = SunAngleTime(jd, t[0] / 24, m.Fajr, lat, ccw: true);
            double sunrise = SunAngleTime(jd, t[1] / 24, 0.833, lat, ccw: true);
            double dhuhr = MidDay(jd, t[2] / 24);
            double asr = AsrTime(jd, t[3] / 24, hanafi ? 2 : 1, lat);
            double sunset = SunAngleTime(jd, t[4] / 24, 0.833, lat, ccw: false);
            double isha = m.IshaMinutes > 0 ? sunset + m.IshaMinutes / 60.0 : SunAngleTime(jd, t[5] / 24, m.Isha, lat, ccw: false);
            t = new[] { fajr, sunrise, dhuhr, asr, sunset, isha };
        }

        var result = new DateTime[6];
        for (int i = 0; i < 6; i++)
        {
            double hours = t[i] + tz - lon / 15;
            int minutes = (int)Math.Round(hours * 60) + (adjust != null && i < adjust.Length ? adjust[i] : 0);
            result[i] = date.Date.AddMinutes(minutes);
        }
        return result;
    }

    /// <summary>مواقيت اليوم حسب الإعدادات الحالية (مدينة من القائمة أو إحداثيات يدوية)</summary>
    /// <summary>الموقع الحالي من الإعدادات: مدينة من القائمة أو إحداثيات يدوية</summary>
    public static (double Lat, double Lon) Location()
    {
        var city = Cities.FirstOrDefault(c => c.Key == Settings.CityKey);
        return (city?.Lat ?? Settings.Lat, city?.Lon ?? Settings.Lon);
    }

    /// <summary>اتجاه القبلة بالدرجات من الشمال الجغرافي باتجاه عقارب الساعة (دائرة عظمى نحو الكعبة)</summary>
    public static double Qibla(double lat, double lon)
    {
        const double kLat = 21.422487, kLon = 39.826206;
        double dl = (kLon - lon) * Math.PI / 180, p = lat * Math.PI / 180, pk = kLat * Math.PI / 180;
        double q = Math.Atan2(Math.Sin(dl), Math.Cos(p) * Math.Tan(pk) - Math.Sin(p) * Math.Cos(dl)) * 180 / Math.PI;
        return (q + 360) % 360;
    }

    static readonly string[] Directions = { "الشمال", "الشمال الشرقي", "الشرق", "الجنوب الشرقي", "الجنوب", "الجنوب الغربي", "الغرب", "الشمال الغربي" };
    public static string DirectionName(double deg) => Directions[(int)Math.Round(deg / 45) % 8];

    public static DateTime[] ForSettings(DateTime date)
    {
        var city = Cities.FirstOrDefault(c => c.Key == Settings.CityKey);
        var (lat, lon) = Location();
        double tz = city != null ? UtcOffset(city.TzId, date, Settings.ManualUtcOffset) : Settings.ManualUtcOffset;
        var m = Method(Settings.Method);
        // أم القرى رسمياً: العشاء بعد المغرب بساعتين في رمضان بدلاً من ساعة ونصف
        if (m.IshaMinutes > 0 && Settings.RamadanMode && Settings.RamadanIsha && Hijri.IsRamadan(date, Settings.HijriAdjust))
            m = m with { IshaMinutes = 120 };
        return Compute(date, lat, lon, tz, m, Settings.AsrHanafi, Settings.Adjust);
    }

    /// <summary>الصلاة القادمة (الشروق مستثنى)</summary>
    public static (string Name, DateTime At) Next(DateTime now)
    {
        foreach (var day in new[] { now.Date, now.Date.AddDays(1) })
        {
            var t = ForSettings(day);
            for (int i = 0; i < 6; i++)
                if (i != 1 && t[i] > now) return (Names[i], t[i]);
        }
        return ("", DateTime.MaxValue);
    }

    // ───── الفلك ─────
    static double Julian(int y, int m, int d)
    {
        if (m <= 2) { y--; m += 12; }
        double a = Math.Floor(y / 100.0), b = 2 - a + Math.Floor(a / 4);
        return Math.Floor(365.25 * (y + 4716)) + Math.Floor(30.6001 * (m + 1)) + d + b - 1524.5;
    }

    static double Dsin(double d) => Math.Sin(d * Math.PI / 180);
    static double Dcos(double d) => Math.Cos(d * Math.PI / 180);
    static double Dtan(double d) => Math.Tan(d * Math.PI / 180);
    static double Darcsin(double x) => Math.Asin(x) * 180 / Math.PI;
    static double Darccos(double x) => Math.Acos(x) * 180 / Math.PI;
    static double Darctan2(double y, double x) => Math.Atan2(y, x) * 180 / Math.PI;
    static double Darccot(double x) => Math.Atan(1 / x) * 180 / Math.PI;
    static double Fix(double a, double b) { a -= b * Math.Floor(a / b); return a < 0 ? a + b : a; }

    /// <summary>ميل الشمس ومعادلة الزمن (خوارزمية المرصد البحري الأمريكي المبسطة)</summary>
    static (double Decl, double EqT) SunPosition(double jd)
    {
        double D = jd - 2451545.0;
        double g = Fix(357.529 + 0.98560028 * D, 360);
        double q = Fix(280.459 + 0.98564736 * D, 360);
        double L = Fix(q + 1.915 * Dsin(g) + 0.020 * Dsin(2 * g), 360);
        double e = 23.439 - 0.00000036 * D;
        double RA = Darctan2(Dcos(e) * Dsin(L), Dcos(L)) / 15;
        double eqt = q / 15 - Fix(RA, 24);
        if (eqt > 12) eqt -= 24;
        if (eqt < -12) eqt += 24;
        return (Darcsin(Dsin(e) * Dsin(L)), eqt);
    }

    /// <summary>وقت الزوال (بتوقيت UTC + خط الطول/١٥ يُطرح لاحقاً)</summary>
    static double MidDay(double jd, double portion) => Fix(12 - SunPosition(jd + portion).EqT, 24);

    static double SunAngleTime(double jd, double portion, double angle, double lat, bool ccw)
    {
        var (decl, _) = SunPosition(jd + portion);
        double noon = MidDay(jd, portion);
        double cos = (-Dsin(angle) - Dsin(decl) * Dsin(lat)) / (Dcos(decl) * Dcos(lat));
        double t = Darccos(Math.Clamp(cos, -1, 1)) / 15;
        return noon + (ccw ? -t : t);
    }

    static double AsrTime(double jd, double portion, int factor, double lat)
    {
        double decl = SunPosition(jd + portion).Decl;
        double angle = -Darccot(factor + Dtan(Math.Abs(lat - decl)));
        return SunAngleTime(jd, portion, angle, lat, ccw: false);
    }
}
