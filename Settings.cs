using System.Globalization;
using Microsoft.Win32;

namespace Thaghr;

/// <summary>الإعدادات تُحفظ في جدول settings بقاعدة البيانات المحلية. أي تغيير يُحفظ فوراً ويُطلق Changed.</summary>
public static class Settings
{
    // ───── المظهر ─────
    public static string ThemeKey = Palette.DefaultKey;
    public static bool FollowWindows = false;     // رَقّ للفاتح وثغر للداكن حسب ويندوز
    public static double UiScale = 1.0;           // حجم خط الواجهة كلها (٠٫٩ – ١٫٤)
    /// <summary>مضاعِف لارتفاع السطر الطبيعي للخط (Cairo نفسه ≈ ١٫٩ من حجمه، فـ«عادي» أوسع من ١٫٧ المطلوبة)</summary>
    public static double LineSpacing = 1.0;

    // ───── التذكيرات ─────
    public static bool NotificationsEnabled = true;
    public static int IntervalMinutes = 10;
    public static HashSet<string> ReminderCats = new() { "reminder", "adhkar" };   // reminder / adhkar / dua
    public static bool QuietEnabled = false;
    public static int QuietFrom = 23 * 60, QuietTo = 7 * 60;   // دقائق من بداية اليوم
    public static bool Sound = false;
    public static bool FridayReminders = true;

    // ───── مواقيت الصلاة ─────
    public static bool PrayerEnabled = false;
    public static string CityKey = "cairo";
    public static double Lat = 30.0444, Lon = 31.2357, ManualUtcOffset = 2;   // للمدينة «يدوي»
    public static string Method = "egypt";
    public static bool AsrHanafi = false;
    public static int PreAdhanMinutes = 10;       // 0 = بلا تنبيه قبل الأذان
    public static bool AdhanNotify = true;
    public static int[] Adjust = new int[6];      // تعديل يدوي بالدقائق: الفجر، الشروق، الظهر، العصر، المغرب، العشاء
    public static bool TimedAdhkar = true;        // أذكار الصباح بعد الفجر والمساء بعد العصر
    public static int MorningAt = 6 * 60, EveningAt = 16 * 60;   // عند إيقاف المواقيت
    public static int HijriAdjust = 0;            // −١ / ٠ / +١ يوم

    // ───── القراءة ─────
    public static bool ShowDiacritics = true;
    public static bool HideVerseDiacritics = false;
    public static bool TrackRead = true;          // «مقروء» وحفظ آخر موضع
    public static bool ShowReadBadge = true;
    public static bool ShowReadingTime = true;
    public static string ReadingFont = "cairo";   // cairo / amiri
    public static bool FavoritesEnabled = true;
    public static bool FontButtons = true;
    public static double ReaderScale = 1.0;
    public static readonly string[] StorySections = { "prophets", "battles", "seerah", "companion" };
    public static HashSet<string> TrackedSections = new(StorySections);

    // ───── النظام ─────
    public static bool RunAtStartup = false;
    public static bool CloseToTray = true;

    /// <summary>يُطلق بعد كل حفظ لتُطبَّق التغييرات فوراً (ثيم، خط، مؤقتات)</summary>
    public static event Action Changed;

    public static bool IsTracked(string section) => TrackRead && TrackedSections.Contains(section);

    public static void SaveReaderScale(double s)
    {
        ReaderScale = Math.Clamp(Math.Round(s, 2), 0.8, 1.8);
        Database.SetSetting("reader_scale", D(ReaderScale));
    }

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName = "Thaghr";
    const string OldAppName = "GundiBatout";

    static string D(double v) => v.ToString(CultureInfo.InvariantCulture);
    static string B(bool v) => v ? "1" : "0";
    static bool GetB(string k, bool def) { var v = Database.GetSetting(k); return v == null ? def : v == "1"; }
    static int GetI(string k, int def, int min, int max) => int.TryParse(Database.GetSetting(k), out var v) ? Math.Clamp(v, min, max) : def;
    static double GetD(string k, double def, double min, double max) =>
        double.TryParse(Database.GetSetting(k), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? Math.Clamp(v, min, max) : def;
    static HashSet<string> GetSet(string k, IEnumerable<string> def) { var v = Database.GetSetting(k); return v == null ? new(def) : new(v.Split(',', StringSplitOptions.RemoveEmptyEntries)); }

    public static void Load()
    {
        // الإصدار القديم كان فيه مفتاح «dark» فقط: الفاتح ← رَقّ
        ThemeKey = Database.GetSetting("theme") ?? (Database.GetSetting("dark") == "0" ? "raqq" : Palette.DefaultKey);
        FollowWindows = GetB("follow_windows", false);
        UiScale = GetD("ui_scale", 1.0, 0.9, 1.4);
        LineSpacing = GetD("line_spacing", 1.0, 0.85, 1.4);

        NotificationsEnabled = GetB("notify", true);
        IntervalMinutes = GetI("interval", 10, 1, 240);
        ReminderCats = GetSet("reminder_cats", new[] { "reminder", "adhkar" });
        QuietEnabled = GetB("quiet", false);
        QuietFrom = GetI("quiet_from", 23 * 60, 0, 1439);
        QuietTo = GetI("quiet_to", 7 * 60, 0, 1439);
        Sound = GetB("sound", false);
        FridayReminders = GetB("friday", true);

        PrayerEnabled = GetB("prayer", false);
        CityKey = Database.GetSetting("city") ?? "cairo";
        Lat = GetD("lat", 30.0444, -66, 66);
        Lon = GetD("lon", 31.2357, -180, 180);
        ManualUtcOffset = GetD("utc_offset", 2, -12, 14);
        Method = Database.GetSetting("method") ?? "egypt";
        AsrHanafi = GetB("asr_hanafi", false);
        PreAdhanMinutes = GetI("pre_adhan", 10, 0, 60);
        AdhanNotify = GetB("adhan_notify", true);
        var adj = (Database.GetSetting("adjust") ?? "").Split(',');
        for (int i = 0; i < 6; i++) Adjust[i] = i < adj.Length && int.TryParse(adj[i], out var a) ? Math.Clamp(a, -30, 30) : 0;
        TimedAdhkar = GetB("timed_adhkar", true);
        MorningAt = GetI("morning_at", 6 * 60, 0, 1439);
        EveningAt = GetI("evening_at", 16 * 60, 0, 1439);
        HijriAdjust = GetI("hijri_adjust", 0, -2, 2);

        ShowDiacritics = GetB("diacritics", true);
        HideVerseDiacritics = GetB("verse_diacritics_off", false);
        TrackRead = GetB("track_read", true);
        ShowReadBadge = GetB("show_read", true);
        ShowReadingTime = GetB("reading_time", true);
        ReadingFont = Database.GetSetting("reading_font") ?? "cairo";
        FavoritesEnabled = GetB("fav_enabled", true);
        FontButtons = GetB("font_buttons", true);
        ReaderScale = GetD("reader_scale", 1.0, 0.8, 1.8);
        TrackedSections = GetSet("track_sections", StorySections);

        CloseToTray = GetB("close_to_tray", true);
        // الحقيقة في الريجستري (قد يضبطها المثبّت أو يحذفها إلغاء التثبيت)
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            RunAtStartup = k?.GetValue(AppName) != null || k?.GetValue(OldAppName) != null;
        }
        catch { RunAtStartup = false; }
        if (RunAtStartup) ApplyStartup();   // يحوّل قيمة الإصدار القديم إلى الاسم الجديد
        ApplyTheme();
    }

    public static void Save()
    {
        var kv = new Dictionary<string, string>
        {
            ["theme"] = ThemeKey, ["follow_windows"] = B(FollowWindows), ["ui_scale"] = D(UiScale), ["line_spacing"] = D(LineSpacing),
            ["notify"] = B(NotificationsEnabled), ["interval"] = IntervalMinutes.ToString(), ["reminder_cats"] = string.Join(",", ReminderCats),
            ["quiet"] = B(QuietEnabled), ["quiet_from"] = QuietFrom.ToString(), ["quiet_to"] = QuietTo.ToString(),
            ["sound"] = B(Sound), ["friday"] = B(FridayReminders),
            ["prayer"] = B(PrayerEnabled), ["city"] = CityKey, ["lat"] = D(Lat), ["lon"] = D(Lon), ["utc_offset"] = D(ManualUtcOffset),
            ["method"] = Method, ["asr_hanafi"] = B(AsrHanafi), ["pre_adhan"] = PreAdhanMinutes.ToString(), ["adhan_notify"] = B(AdhanNotify),
            ["adjust"] = string.Join(",", Adjust), ["timed_adhkar"] = B(TimedAdhkar), ["morning_at"] = MorningAt.ToString(),
            ["evening_at"] = EveningAt.ToString(), ["hijri_adjust"] = HijriAdjust.ToString(),
            ["diacritics"] = B(ShowDiacritics), ["verse_diacritics_off"] = B(HideVerseDiacritics), ["track_read"] = B(TrackRead),
            ["show_read"] = B(ShowReadBadge), ["reading_time"] = B(ShowReadingTime), ["reading_font"] = ReadingFont,
            ["fav_enabled"] = B(FavoritesEnabled), ["font_buttons"] = B(FontButtons), ["track_sections"] = string.Join(",", TrackedSections),
            ["close_to_tray"] = B(CloseToTray),
        };
        Database.SetSettings(kv);
        ApplyStartup();
        ApplyTheme();
        Changed?.Invoke();
    }

    /// <summary>مسح كل الإعدادات (لا يمس التقدم ولا المفضلة ولا السبحة) ثم إعادة التحميل</summary>
    public static void ResetToDefaults()
    {
        Database.DeleteSettings(new[] { "theme", "dark", "follow_windows", "ui_scale", "line_spacing", "notify", "interval", "reminder_cats",
            "quiet", "quiet_from", "quiet_to", "sound", "friday", "prayer", "city", "lat", "lon", "utc_offset", "method", "asr_hanafi",
            "pre_adhan", "adhan_notify", "adjust", "timed_adhkar", "morning_at", "evening_at", "hijri_adjust", "diacritics",
            "verse_diacritics_off", "track_read", "show_read", "reading_time", "reading_font", "fav_enabled", "font_buttons",
            "reader_scale", "track_sections", "close_to_tray" });
        RunAtStartup = false;
        Load();
        Save();
    }

    public static void ApplyTheme()
    {
        string key = ThemeKey;
        if (FollowWindows) key = WindowsIsLight() ? "raqq" : Palette.DefaultKey;
        Theme.P = Palette.Get(key);
        Theme.Scale = (float)UiScale;
    }

    static bool WindowsIsLight()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 1;
        }
        catch { return false; }
    }

    static void ApplyStartup()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
            if (key == null) return;
            key.DeleteValue(OldAppName, false);
            if (RunAtStartup)
                key.SetValue(AppName, "\"" + Application.ExecutablePath + "\" --tray");
            else
                key.DeleteValue(AppName, false);
        }
        catch { /* لا نوقف التطبيق لو فشل التسجيل */ }
    }
}
