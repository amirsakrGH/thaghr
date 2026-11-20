using Microsoft.Win32;

namespace Thaghr;

/// <summary>الإعدادات تُحفظ في جدول settings بقاعدة البيانات المحلية</summary>
public static class Settings
{
    public static int IntervalMinutes = 10;
    public static bool NotificationsEnabled = true;
    public static bool DarkMode = true;
    public static bool RunAtStartup = false;
    public static bool TrackRead = true;      // تفعيل خاصية تسجيل «مقروء» وآخر موضع
    public static bool ShowReadBadge = true;  // إظهار علامة «✓ مقروء» في الفهارس
    public static bool FavoritesEnabled = true;   // زر المفضلة وعرضها
    public static bool FontButtons = true;        // أزرار تكبير/تصغير الخط في صفحة القراءة
    public static double ReaderScale = 1.0;       // مقياس خط القراءة (٠٫٨ – ١٫٨)
    public static readonly string[] StorySections = { "prophets", "battles", "seerah", "companion" };
    /// <summary>الأقسام التي تُسجَّل فيها علامة «مقروء» (قابلة للتخصيص من الإعدادات)</summary>
    public static HashSet<string> TrackedSections = new(StorySections);

    public static bool IsTracked(string section) => TrackRead && TrackedSections.Contains(section);

    public static void SaveReaderScale(double s)
    {
        ReaderScale = Math.Clamp(Math.Round(s, 2), 0.8, 1.8);
        Database.SetSetting("reader_scale", ReaderScale.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName = "Thaghr";
    const string OldAppName = "GundiBatout";

    public static void Load()
    {
        IntervalMinutes = Math.Clamp(int.TryParse(Database.GetSetting("interval"), out var i) ? i : 10, 1, 240);
        NotificationsEnabled = Database.GetSetting("notify") != "0";
        DarkMode = Database.GetSetting("dark") != "0";
        // الحقيقة في الريجستري (قد يضبطها المثبّت أو يحذفها إلغاء التثبيت)
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            RunAtStartup = k?.GetValue(AppName) != null || k?.GetValue(OldAppName) != null;
        }
        catch { RunAtStartup = false; }
        if (RunAtStartup) ApplyStartup();   // يحوّل قيمة الإصدار القديم إلى الاسم الجديد
        TrackRead = Database.GetSetting("track_read") != "0";
        ShowReadBadge = Database.GetSetting("show_read") != "0";
        FavoritesEnabled = Database.GetSetting("fav_enabled") != "0";
        FontButtons = Database.GetSetting("font_buttons") != "0";
        ReaderScale = double.TryParse(Database.GetSetting("reader_scale"), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var sc) ? Math.Clamp(sc, 0.8, 1.8) : 1.0;
        var ts = Database.GetSetting("track_sections");
        TrackedSections = ts == null ? new HashSet<string>(StorySections)
            : new HashSet<string>(ts.Split(',', StringSplitOptions.RemoveEmptyEntries));
        Theme.Dark = DarkMode;
    }

    public static void Save()
    {
        Database.SetSetting("interval", IntervalMinutes.ToString());
        Database.SetSetting("notify", NotificationsEnabled ? "1" : "0");
        Database.SetSetting("dark", DarkMode ? "1" : "0");
        Database.SetSetting("track_read", TrackRead ? "1" : "0");
        Database.SetSetting("show_read", ShowReadBadge ? "1" : "0");
        Database.SetSetting("fav_enabled", FavoritesEnabled ? "1" : "0");
        Database.SetSetting("font_buttons", FontButtons ? "1" : "0");
        Database.SetSetting("track_sections", string.Join(",", TrackedSections));
        Theme.Dark = DarkMode;
        ApplyStartup();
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
