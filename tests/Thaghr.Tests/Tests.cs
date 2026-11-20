using Thaghr;
using Xunit;

public class ArabicTextTests
{
    const string Fatiha = "بِسْمِ اللَّهِ الرَّحْمَٰنِ الرَّحِيمِ";

    [Fact]
    public void RemovesAllHarakatButNoLetters()
    {
        Assert.Equal("بسم الله الرحمن الرحيم", ArabicText.RemoveDiacritics(Fatiha));
        Assert.Equal("سبحان الله", ArabicText.RemoveDiacritics("سُبْحَانَ اللَّهِ"));
        Assert.Equal("ثغر ١٢", ArabicText.RemoveDiacritics("ثَغْرٌ ١٢"));
    }

    [Fact]
    public void QuranicStopMarksAreRemoved()
    {
        // ۖ (U+06D6) و ۚ (U+06DA) علامات وقف تُحذف مع التشكيل
        Assert.Equal("لا ريب فيه هدى", ArabicText.RemoveDiacritics("لَا رَيْبَ ۛ فِيهِ ۛ هُدًى").Replace("  ", " "));
    }

    [Fact]
    public void KeepsVersesWhenAsked()
    {
        string s = "قال تعالى: ﴿إِنَّ مَعَ الْعُسْرِ يُسْرًا﴾ وَهَذَا وَعْدٌ";
        Assert.Equal("قال تعالى: ﴿إِنَّ مَعَ الْعُسْرِ يُسْرًا﴾ وهذا وعد", ArabicText.RemoveDiacritics(s, keepVerses: true));
        Assert.Equal("قال تعالى: ﴿إن مع العسر يسرا﴾ وهذا وعد", ArabicText.RemoveDiacritics(s, keepVerses: false));
    }

    [Theory]
    [InlineData("أَذْكَارُ الصَّبَاحِ", "اذكار الصباح")]
    [InlineData("إبراهيم", "ابراهيم")]
    [InlineData("آدم", "ادم")]
    [InlineData("موسى", "موسي")]
    [InlineData("الكعبة", "الكعبه")]
    [InlineData("صــبــر", "صبر")]
    public void NormalizeForSearch(string input, string expected) => Assert.Equal(expected, ArabicText.Normalize(input));

    [Fact]
    public void EmptyInputs()
    {
        Assert.Equal("", ArabicText.RemoveDiacritics(null));
        Assert.Equal("", ArabicText.Normalize(""));
        Assert.Equal(0, ArabicText.ReadingMinutes(" "));
        Assert.Equal("١٢٣", ArabicText.Num(123));
    }
}

public class PrayerTimesTests
{
    // المرجع: api.aladhan.com (الهيئة المصرية method=5، أم القرى method=4)، جُلبت أثناء التطوير
    [Theory]
    [InlineData(30.0444, 31.2357, "Egypt Standard Time", "egypt", 2026, 6, 21, "04:08 05:54 12:57 16:32 19:59 21:33")]
    [InlineData(30.0444, 31.2357, "Egypt Standard Time", "egypt", 2026, 12, 21, "05:14 06:47 11:53 14:41 16:59 18:23")]
    [InlineData(31.2001, 29.9187, "Egypt Standard Time", "egypt", 2026, 6, 21, "04:08 05:57 13:02 16:41 20:07 21:43")]
    [InlineData(31.2001, 29.9187, "Egypt Standard Time", "egypt", 2026, 12, 21, "05:21 06:55 11:58 14:44 17:02 18:26")]
    [InlineData(21.4225, 39.8262, "Arab Standard Time", "ummalqura", 2026, 6, 21, "04:11 05:39 12:22 15:42 19:06 20:36")]
    [InlineData(21.4225, 39.8262, "Arab Standard Time", "ummalqura", 2026, 12, 21, "05:32 06:54 12:19 15:23 17:44 19:14")]
    public void MatchesReferenceWithinOneMinute(double lat, double lon, string tzId, string method, int y, int m, int d, string expected)
    {
        var date = new DateTime(y, m, d);
        double tz = PrayerTimes.UtcOffset(tzId, date, 0);
        var got = PrayerTimes.Compute(date, lat, lon, tz, PrayerTimes.Method(method), hanafi: false);
        var exp = expected.Split(' ').Select(s => date.Add(TimeSpan.Parse(s))).ToArray();
        for (int i = 0; i < 6; i++)
            Assert.True(Math.Abs((got[i] - exp[i]).TotalMinutes) <= 1, $"{PrayerTimes.Names[i]}: got {got[i]:HH:mm}, expected {exp[i]:HH:mm}");
    }

    [Fact]
    public void HanafiAsrIsLater()
    {
        var date = new DateTime(2026, 3, 1);
        var shafii = PrayerTimes.Compute(date, 30.0444, 31.2357, 2, PrayerTimes.Method("egypt"), false);
        var hanafi = PrayerTimes.Compute(date, 30.0444, 31.2357, 2, PrayerTimes.Method("egypt"), true);
        Assert.True(hanafi[3] > shafii[3].AddMinutes(30));
    }

    [Fact]
    public void AllCitiesHaveValidTimeZones()
    {
        foreach (var c in PrayerTimes.Cities)
            Assert.NotNull(TimeZoneInfo.FindSystemTimeZoneById(c.TzId));
    }
}

public class PaletteTests
{
    [Fact]
    public void EveryThemePassesWcagAA()
    {
        foreach (var p in Palette.All)
        {
            void Check(string what, System.Drawing.Color fg, System.Drawing.Color bg, double min)
            {
                double r = Palette.Contrast(fg, bg);
                Assert.True(r >= min, $"{p.Key} {what}: {r:F2} < {min}");
            }
            foreach (var (bgName, bg) in new[] { ("bg", p.Bg), ("card", p.Card), ("sidebar", p.Sidebar), ("selection", p.Selection), ("hover", p.CardHover), ("verse", p.VerseBg) })
            {
                Check("text/" + bgName, p.Text, bg, 7);        // نص القراءة الطويلة: هدف ٧:١
                Check("subtext/" + bgName, p.SubText, bg, 4.5);
            }
            foreach (var (bgName, bg) in new[] { ("bg", p.Bg), ("card", p.Card), ("sidebar", p.Sidebar) })
                Check("gold/" + bgName, p.Gold, bg, 4.5);
            Check("onGold", p.OnGold, p.Gold, 4.5);
            Check("onAccent", p.OnAccent, p.Accent, 4.5);
            Check("success", p.Success, p.Card, 4.5);
            Assert.NotEqual(System.Drawing.Color.White.ToArgb(), p.Bg.ToArgb());
            Assert.NotEqual(System.Drawing.Color.Black.ToArgb(), p.Bg.ToArgb());
        }
    }
}
