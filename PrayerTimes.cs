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
        // ───── مدن إضافية (v2.2) ─────
        new("october", "٦ أكتوبر", "مصر", 29.9285, 30.9188, EG),
        new("asher", "العاشر من رمضان", "مصر", 30.2969, 31.7466, EG),
        new("shubra", "شبرا الخيمة", "مصر", 30.1286, 31.2422, EG),
        new("helwan", "حلوان", "مصر", 29.8414, 31.3008, EG),
        new("mahalla", "المحلة الكبرى", "مصر", 30.9697, 31.1663, EG),
        new("kafrdawwar", "كفر الدوار", "مصر", 31.1339, 30.1297, EG),
        new("zifta", "زفتى", "مصر", 30.7142, 31.2443, EG),
        new("mitghamr", "ميت غمر", "مصر", 30.7158, 31.2617, EG),
        new("desouk", "دسوق", "مصر", 31.1325, 30.6478, EG),
        new("bilbeis", "بلبيس", "مصر", 30.4204, 31.5616, EG),
        new("faqous", "فاقوس", "مصر", 30.7277, 31.7966, EG),
        new("sinbillawin", "السنبلاوين", "مصر", 30.8869, 31.4575, EG),
        new("talkha", "طلخا", "مصر", 31.0539, 31.3779, EG),
        new("manzala", "المنزلة", "مصر", 31.1590, 31.9363, EG),
        new("rasalbar", "رأس البر", "مصر", 31.5106, 31.8280, EG),
        new("quesna", "قويسنا", "مصر", 30.5634, 31.1473, EG),
        new("menouf", "منوف", "مصر", 30.4659, 30.9318, EG),
        new("sadat", "مدينة السادات", "مصر", 30.3767, 30.5113, EG),
        new("itay", "إيتاي البارود", "مصر", 30.8890, 30.6658, EG),
        new("rashid", "رشيد", "مصر", 31.4044, 30.4164, EG),
        new("benimazar", "بني مزار", "مصر", 28.5036, 30.8001, EG),
        new("mallawi", "ملوي", "مصر", 27.7314, 30.8417, EG),
        new("maghagha", "مغاغة", "مصر", 28.6481, 30.8423, EG),
        new("dairut", "ديروط", "مصر", 27.5560, 30.8114, EG),
        new("manfalut", "منفلوط", "مصر", 27.3100, 30.9706, EG),
        new("tahta", "طهطا", "مصر", 26.7693, 31.5021, EG),
        new("girga", "جرجا", "مصر", 26.3381, 31.8916, EG),
        new("akhmim", "أخميم", "مصر", 26.5629, 31.7446, EG),
        new("naghammadi", "نجع حمادي", "مصر", 26.0491, 32.2417, EG),
        new("qus", "قوص", "مصر", 25.9142, 32.7633, EG),
        new("esna", "إسنا", "مصر", 25.2934, 32.5537, EG),
        new("edfu", "إدفو", "مصر", 24.9781, 32.8739, EG),
        new("komombo", "كوم أمبو", "مصر", 24.4763, 32.9302, EG),
        new("safaga", "سفاجا", "مصر", 26.7344, 33.9367, EG),
        new("quseir", "القصير", "مصر", 26.1052, 34.2779, EG),
        new("marsaalam", "مرسى علم", "مصر", 25.0676, 34.8790, EG),
        new("dahab", "دهب", "مصر", 28.5091, 34.5136, EG),
        new("nuweiba", "نويبع", "مصر", 29.0390, 34.6635, EG),
        new("tor", "الطور", "مصر", 28.2420, 33.6222, EG),
        new("siwa", "سيوة", "مصر", 29.2032, 25.5195, EG),
        new("mut", "الداخلة (موط)", "مصر", 25.4948, 28.9790, EG),
        new("farafra", "الفرافرة", "مصر", 27.0581, 27.9706, EG),
        new("alamein", "العلمين", "مصر", 30.8333, 28.9500, EG),
        new("taif", "الطائف", "السعودية", 21.2703, 40.4158, "Arab Standard Time"),
        new("abha", "أبها", "السعودية", 18.2164, 42.5053, "Arab Standard Time"),
        new("tabuk", "تبوك", "السعودية", 28.3835, 36.5662, "Arab Standard Time"),
        new("buraidah", "بريدة", "السعودية", 26.3260, 43.9750, "Arab Standard Time"),
        new("hail", "حائل", "السعودية", 27.5114, 41.6900, "Arab Standard Time"),
        new("khobar", "الخبر", "السعودية", 26.2172, 50.1971, "Arab Standard Time"),
        new("yanbu", "ينبع", "السعودية", 24.0895, 38.0618, "Arab Standard Time"),
        new("jazan", "جازان", "السعودية", 16.8892, 42.5511, "Arab Standard Time"),
        new("najran", "نجران", "السعودية", 17.5656, 44.2289, "Arab Standard Time"),
        new("hofuf", "الأحساء (الهفوف)", "السعودية", 25.3833, 49.5833, "Arab Standard Time"),
        new("jubail", "الجبيل", "السعودية", 27.0046, 49.6460, "Arab Standard Time"),
        new("sharjah", "الشارقة", "الإمارات", 25.3463, 55.4209, "Arabian Standard Time"),
        new("ajman", "عجمان", "الإمارات", 25.4052, 55.5136, "Arabian Standard Time"),
        new("alain", "العين", "الإمارات", 24.2075, 55.7447, "Arabian Standard Time"),
        new("rak", "رأس الخيمة", "الإمارات", 25.8007, 55.9762, "Arabian Standard Time"),
        new("fujairah", "الفجيرة", "الإمارات", 25.1288, 56.3265, "Arabian Standard Time"),
        new("salalah", "صلالة", "عُمان", 17.0151, 54.0924, "Arabian Standard Time"),
        new("sohar", "صحار", "عُمان", 24.3474, 56.7298, "Arabian Standard Time"),
        new("nizwa", "نزوى", "عُمان", 22.9333, 57.5333, "Arabian Standard Time"),
        new("jahra", "الجهراء", "الكويت", 29.3375, 47.6581, "Arab Standard Time"),
        new("wakrah", "الوكرة", "قطر", 25.1659, 51.6038, "Arab Standard Time"),
        new("muharraq", "المحرق", "البحرين", 26.2572, 50.6119, "Arab Standard Time"),
        new("aden", "عدن", "اليمن", 12.7855, 45.0187, "Arab Standard Time"),
        new("taiz", "تعز", "اليمن", 13.5795, 44.0209, "Arab Standard Time"),
        new("basra", "البصرة", "العراق", 30.5085, 47.7804, "Arabic Standard Time"),
        new("mosul", "الموصل", "العراق", 36.3350, 43.1189, "Arabic Standard Time"),
        new("erbil", "أربيل", "العراق", 36.1912, 44.0092, "Arabic Standard Time"),
        new("aleppo", "حلب", "سوريا", 36.2021, 37.1343, "Syria Standard Time"),
        new("homs", "حمص", "سوريا", 34.7324, 36.7137, "Syria Standard Time"),
        new("irbid", "إربد", "الأردن", 32.5568, 35.8479, "Jordan Standard Time"),
        new("zarqa", "الزرقاء", "الأردن", 32.0728, 36.0880, "Jordan Standard Time"),
        new("aqaba", "العقبة", "الأردن", 29.5267, 35.0078, "Jordan Standard Time"),
        new("tripolilb", "طرابلس (لبنان)", "لبنان", 34.4367, 35.8497, "Middle East Standard Time"),
        new("benghazi", "بنغازي", "ليبيا", 32.1167, 20.0667, "Libya Standard Time"),
        new("misrata", "مصراتة", "ليبيا", 32.3754, 15.0925, "Libya Standard Time"),
        new("sabha", "سبها", "ليبيا", 27.0377, 14.4283, "Libya Standard Time"),
        new("oran", "وهران", "الجزائر", 35.6971, -0.6308, "W. Central Africa Standard Time"),
        new("constantine", "قسنطينة", "الجزائر", 36.3650, 6.6147, "W. Central Africa Standard Time"),
        new("annaba", "عنابة", "الجزائر", 36.9000, 7.7667, "W. Central Africa Standard Time"),
        new("setif", "سطيف", "الجزائر", 36.1911, 5.4137, "W. Central Africa Standard Time"),
        new("sfax", "صفاقس", "تونس", 34.7406, 10.7603, "W. Central Africa Standard Time"),
        new("sousse", "سوسة", "تونس", 35.8256, 10.6084, "W. Central Africa Standard Time"),
        new("kairouan", "القيروان", "تونس", 35.6781, 10.0963, "W. Central Africa Standard Time"),
        new("casablanca", "الدار البيضاء", "المغرب", 33.5731, -7.5898, "Morocco Standard Time"),
        new("fes", "فاس", "المغرب", 34.0181, -5.0078, "Morocco Standard Time"),
        new("marrakesh", "مراكش", "المغرب", 31.6295, -7.9811, "Morocco Standard Time"),
        new("tangier", "طنجة", "المغرب", 35.7595, -5.8340, "Morocco Standard Time"),
        new("agadir", "أكادير", "المغرب", 30.4278, -9.5981, "Morocco Standard Time"),
        new("oujda", "وجدة", "المغرب", 34.6814, -1.9086, "Morocco Standard Time"),
        new("portsudan", "بورتسودان", "السودان", 19.6158, 37.2164, "Sudan Standard Time"),
        new("omdurman", "أم درمان", "السودان", 15.6445, 32.4777, "Sudan Standard Time"),
        new("nouadhibou", "نواذيبو", "موريتانيا", 20.9310, -17.0347, "Greenwich Standard Time"),
        new("djibouti", "جيبوتي", "جيبوتي", 11.5721, 43.1456, "E. Africa Standard Time"),
        new("mogadishu", "مقديشو", "الصومال", 2.0469, 45.3182, "E. Africa Standard Time"),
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
        // خطوط العرض العالية: إن لم تبلغ الشمس زاوية الفجر/العشاء (أو بعُد الوقت جداً) فالحد = نسبة الزاوية من الليل
        // (طريقة Angle-based في PrayTimes.org). في المدن العربية لا تتجاوز الأوقات هذا الحد فلا يتغير شيء
        double night = 24 - (t[4] - t[1]);
        double fajrMax = m.Fajr / 60 * night;
        if (double.IsNaN(t[0]) || t[1] - t[0] > fajrMax) t[0] = t[1] - fajrMax;
        if (m.IshaMinutes <= 0)
        {
            double ishaMax = m.Isha / 60 * night;
            if (double.IsNaN(t[5]) || t[5] - t[4] > ishaMax) t[5] = t[4] + ishaMax;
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
