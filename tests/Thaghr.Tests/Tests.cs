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
    /// <summary>لندن في يونيو: الشمس لا تنزل ١٨° فكان الفجر يقع عند منتصف الليل الشمسي (~٠١:٠٠). الحد = ١٨/٦٠ من الليل</summary>
    [Fact]
    public void HighLatitudeFajrAndIshaStayWithinTheNight()
    {
        var t = PrayerTimes.Compute(new DateTime(2026, 6, 21), 51.5074, -0.1278, 1, PrayerTimes.Method("mwl"), false);
        Assert.InRange(t[0].TimeOfDay, TimeSpan.FromHours(2), TimeSpan.FromHours(3));          // الفجر نحو ٠٢:٢٠
        Assert.InRange(t[5].TimeOfDay, new TimeSpan(22, 45, 0), new TimeSpan(23, 59, 0));    // العشاء نحو ٢٣:٣٠
        Assert.True(t[0] < t[1] && t[4] < t[5]);
    }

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

public class RamadanAndPlanTests
{
    [Fact]
    public void DetectsRamadan1447()
    {
        // رمضان ١٤٤٧ بتقويم أم القرى: ١٨ فبراير – ١٩ مارس ٢٠٢٦ تقريباً
        Assert.True(Hijri.IsRamadan(new DateTime(2026, 3, 1), 0));
        Assert.False(Hijri.IsRamadan(new DateTime(2026, 4, 15), 0));
        Assert.False(Hijri.IsRamadan(new DateTime(2026, 1, 10), 0));
    }

    [Fact]
    public void UmmAlQuraIshaIs120MinutesInRamadanOnly()
    {
        Settings.CityKey = "makkah"; Settings.Method = "ummalqura"; Settings.Adjust = new int[6];
        Settings.RamadanMode = true; Settings.RamadanIsha = true; Settings.HijriAdjust = 0;
        var ramadan = PrayerTimes.ForSettings(new DateTime(2026, 3, 1));
        var normal = PrayerTimes.ForSettings(new DateTime(2026, 5, 1));
        Assert.Equal(120, (ramadan[5] - ramadan[4]).TotalMinutes);
        Assert.Equal(90, (normal[5] - normal[4]).TotalMinutes);
        Settings.RamadanIsha = false;
        var off = PrayerTimes.ForSettings(new DateTime(2026, 3, 1));
        Assert.Equal(90, (off[5] - off[4]).TotalMinutes);
    }

    [Theory]
    [InlineData(0, 7, 24, 0)]     // يوم البداية: لا شيء متوقّع بعد
    [InlineData(6, 7, 24, 0)]
    [InlineData(7, 7, 24, 1)]     // بعد أسبوع: قصة واحدة
    [InlineData(30, 1, 24, 24)]   // لا يتجاوز عدد القصص
    [InlineData(-3, 7, 24, 0)]    // تاريخ بداية في المستقبل
    public void ExpectedDone(int days, int every, int total, int expected) =>
        Assert.Equal(expected, ReadingPlan.ExpectedDone(days, every, total));

    [Fact]
    public void DueDateIsEndOfCurrentPeriod()
    {
        var start = new DateTime(2026, 11, 1);
        Assert.Equal(new DateTime(2026, 11, 8), ReadingPlan.DueDate(start, 0, 7));
        Assert.Equal(new DateTime(2026, 11, 22), ReadingPlan.DueDate(start, 2, 7));
    }
}

public class QuietHoursTests
{
    [Theory]
    [InlineData(23 * 60 + 30, true)]   // ٢٣:٣٠ داخل ٢٣:٠٠–٠٧:٠٠
    [InlineData(6 * 60 + 59, true)]
    [InlineData(7 * 60, false)]        // النهاية غير مشمولة
    [InlineData(12 * 60, false)]
    public void CrossesMidnight(int minute, bool quiet) => Assert.Equal(quiet, TrayContext.IsQuiet(minute, 23 * 60, 7 * 60));

    [Fact]
    public void SameDayWindowAndEmptyWindow()
    {
        Assert.True(TrayContext.IsQuiet(13 * 60, 12 * 60, 14 * 60));
        Assert.False(TrayContext.IsQuiet(15 * 60, 12 * 60, 14 * 60));
        Assert.False(TrayContext.IsQuiet(15 * 60, 9 * 60, 9 * 60));   // من = إلى: لا هدوء
    }
}

/// <summary>قاعدة بيانات مؤقتة (لا تمس بيانات المستخدم): تصدير ← تغيير ← استيراد ← نفس البيانات</summary>
[Collection("DataDir")]   // Database.DataDir و Quiz ثابتان: هذه الصفوف لا تعمل بالتوازي
public class BackupTests
{
    [Fact]
    public void ExportThenImportRestoresUserData()
    {
        string dir = Path.Combine(Path.GetTempPath(), "thaghr-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "thaghr.db"), Array.Empty<byte>());   // ملف فارغ: لا ترحيل من بيانات حقيقية
        Database.DataDir = dir;
        try
        {
            Assert.True(Database.TryInit());
            Database.SetFav(Database.Prophets, 3, true);
            Database.SaveReading(Database.Prophets, 3, 0.5);
            Database.AddBookmark(Database.Prophets, 3, 4, "نص الفقرة");
            Database.SetSetting("interval", "15");
            string file = Path.Combine(dir, "backup.thaghr.json");
            Database.Export(file);

            Database.ClearFavorites();
            Database.SetSetting("interval", "60");
            Database.SaveReading(Database.Prophets, 3, 0.9);

            Database.Import(file);
            Assert.Contains(3, Database.FavSet(Database.Prophets));
            Assert.Equal("15", Database.GetSetting("interval"));
            Assert.Equal(0.5, Database.GetReading(Database.Prophets, 3).Pos, 3);
            Assert.Single(Database.Bookmarks());

            // ملف ليس نسخة احتياطية: يُرفض ولا يتغير شيء
            string bad = Path.Combine(dir, "bad.json");
            File.WriteAllText(bad, "{\"hello\":1}");
            Assert.Throws<InvalidDataException>(() => Database.Import(bad));
            Assert.Equal("15", Database.GetSetting("interval"));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}

public class QiblaTests
{
    // مراجع معروفة لاتجاه القبلة (درجات من الشمال الجغرافي)
    [Theory]
    [InlineData(30.0444, 31.2357, 136.1)]    // القاهرة
    [InlineData(51.5074, -0.1278, 119.0)]    // لندن
    [InlineData(40.7128, -74.0060, 58.5)]    // نيويورك
    [InlineData(-6.2088, 106.8456, 295.1)]   // جاكرتا
    public void MatchesKnownBearings(double lat, double lon, double expected) =>
        Assert.InRange(PrayerTimes.Qibla(lat, lon), expected - 1, expected + 1);

    [Fact]
    public void DirectionNames()
    {
        Assert.Equal("الجنوب الشرقي", PrayerTimes.DirectionName(136));
        Assert.Equal("الشمال", PrayerTimes.DirectionName(359));
    }
}

public class HijriEventsTests
{
    static DateTime Find(int month, int day)
    {
        for (var d = new DateTime(2026, 1, 1); d < new DateTime(2028, 1, 1); d = d.AddDays(1))
            if (Hijri.Parts(d, 0) == (month, day)) return d;
        throw new Exception("not found");
    }

    [Fact]
    public void ArafahAndAshura()
    {
        Assert.Contains(HijriEvents.For(Find(12, 8), 0), e => e.Text.Contains("عرفة") && e.Minute == 20 * 60);   // مساء الثامن
        Assert.Contains(HijriEvents.For(Find(12, 9), 0), e => e.Text.Contains("عرفة") && e.Minute == 9 * 60);
        Assert.Contains(HijriEvents.For(Find(1, 9), 0), e => e.Text.Contains("عاشوراء"));
    }

    [Fact]
    public void WhiteDaysSkippedInRamadanAndDhulHijjah()
    {
        Assert.Contains(HijriEvents.For(Find(3, 12), 0), e => e.Text.Contains("البيض"));
        Assert.DoesNotContain(HijriEvents.For(Find(9, 12), 0), e => e.Text.Contains("البيض"));
        Assert.DoesNotContain(HijriEvents.For(Find(12, 12), 0), e => e.Text.Contains("البيض"));
    }

    [Fact]
    public void CityKeysAreUnique() =>
        Assert.Equal(PrayerTimes.Cities.Length, PrayerTimes.Cities.Select(c => c.Key).Distinct().Count());
}

[Collection("DataDir")]
public class QuizTests
{
    [Fact]
    public void EveryStoryHasThreeValidQuestions()
    {
        foreach (var (section, count) in new[] { ("prophets", 24), ("seerah", 20) })
            for (int ord = 1; ord <= count; ord++)
            {
                var qs = Quiz.For(section, ord);
                Assert.True(qs.Count == 3, $"{section} {ord}: {qs.Count} questions");
                foreach (var q in qs)
                {
                    Assert.InRange(q.Correct, 0, q.Options.Length - 1);
                    Assert.Equal(q.Options.Length, q.Options.Distinct().Count());
                }
            }
    }

    [Fact]
    public void QuestionWithoutExactlyOneCorrectAnswerIsDropped()
    {
        var all = Quiz.Parse("@ x 1\n? a\n+ one\n+ two\n? b\n- no\n+ yes\n");
        Assert.Single(all[("x", 1)]);
        Assert.Equal(1, all[("x", 1)][0].Correct);
    }
}

[Collection("DataDir")]
public class CorrectionPackTests
{
    static MemoryStream Zip(params (string Name, string Text)[] files)
    {
        var ms = new MemoryStream();
        using (var z = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (n, t) in files)
                using (var w = new StreamWriter(z.CreateEntry(n).Open())) w.Write(t);
        ms.Position = 0;
        return ms;
    }

    const string Good = "title: نوح\norder: 3\n---\n## فصل\nنص";

    [Fact]
    public void AcceptsStoryAndQuiz()
    {
        var files = CorrectionPacks.Validate(Zip(("prophets/03-nuh.md", Good), ("quiz.txt", "@ prophets 3\n? س\n+ نعم\n- لا\n")));
        Assert.Equal(2, files.Count);
        Assert.Contains("prophets/03-nuh.md", files.Keys);
    }

    [Theory]
    [InlineData("../evil.md")]
    [InlineData("prophets/../../evil.md")]
    [InlineData("prophets/x/03.md")]
    [InlineData("other/03.md")]
    [InlineData("prophets/run.exe")]
    public void RejectsUnsafePaths(string name) =>
        Assert.Throws<InvalidDataException>(() => CorrectionPacks.Validate(Zip((name, Good))));

    [Fact]
    public void RejectsWholePackIfOneFileIsBroken() =>
        Assert.Throws<InvalidDataException>(() => CorrectionPacks.Validate(Zip(("prophets/03.md", Good), ("seerah/01.md", "بلا رأس"))));

    [Fact]
    public void InstalledFixReplacesEmbeddedStory()
    {
        string old = Database.DataDir, dir = Path.Combine(Path.GetTempPath(), "thaghr-pack-" + Guid.NewGuid().ToString("N"));
        try
        {
            Database.DataDir = dir;
            Directory.CreateDirectory(Path.Combine(dir, "packs", "seerah"));
            File.WriteAllText(Path.Combine(dir, "packs", "seerah", "01.md"), "title: تصحيح\norder: 1\n---\nنص مصحّح");
            var doc = ContentFiles.All().Single(d => d.Section == "seerah" && d.Order == 1);
            Assert.Equal("نص مصحّح", doc.Body);
            Assert.NotEqual("", CorrectionPacks.Signature());
        }
        finally { Database.DataDir = old; Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("prophets/03-noah.md", "title: نوح\norder: 3\n---\nنص")]       // نفس الرقم مرتين في الحزمة
    [InlineData("seerah/100.md", "title: موقف\norder: 100\n---\nنص")]           // أرقام مواقف السيرة محجوزة
    [InlineData("prophets/77.md", "title: نوح\norder: 77\n---\nنص")]            // لا نبي بهذا الرقم
    public void RejectsConflictingOrders(string name, string text) =>
        Assert.Throws<InvalidDataException>(() => CorrectionPacks.Validate(Zip(("prophets/03-nuh.md", Good), (name, text))));

    /// <summary>كان تصحيحان مثبتان لنفس القصة (أو سيرة برقم ١٠٠) يُفشلان التعبئة فلا يفتح البرنامج أبداً</summary>
    [Fact]
    public void ConflictingInstalledFixesDoNotBreakStartup()
    {
        string old = Database.DataDir, dir = Path.Combine(Path.GetTempPath(), "thaghr-pack-" + Guid.NewGuid().ToString("N"));
        try
        {
            Database.DataDir = dir;
            Directory.CreateDirectory(Path.Combine(dir, "packs", "seerah"));
            Directory.CreateDirectory(Path.Combine(dir, "packs", "prophets"));
            File.WriteAllBytes(Path.Combine(dir, "thaghr.db"), Array.Empty<byte>());
            File.WriteAllText(Path.Combine(dir, "packs", "seerah", "01-a.md"), "title: أ\norder: 1\n---\nنص أ");
            File.WriteAllText(Path.Combine(dir, "packs", "seerah", "01-b.md"), "title: ب\norder: 1\n---\nنص ب");
            File.WriteAllText(Path.Combine(dir, "packs", "seerah", "100.md"), "title: ج\norder: 100\n---\nنص");
            File.WriteAllText(Path.Combine(dir, "packs", "prophets", "77.md"), "title: نوح\norder: 77\n---\nنص");
            Assert.True(Database.TryInit());
            Assert.Equal("نص ب", Database.GetBody(Database.Seerah, 1));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Database.DataDir = old; try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void NewFixReplacesOlderFixForSameStory()
    {
        string old = Database.DataDir, dir = Path.Combine(Path.GetTempPath(), "thaghr-pack-" + Guid.NewGuid().ToString("N"));
        try
        {
            Database.DataDir = dir;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "thaghr.db"), Array.Empty<byte>());
            Assert.True(Database.TryInit());
            foreach (var (name, body) in new[] { ("seerah/01-a.md", "الأول"), ("seerah/01-b.md", "الثاني") })
            {
                string pack = Path.Combine(dir, "p.thaghr-pack");
                using (var z = Zip((name, "title: ت\norder: 1\n---\n" + body)))
                    File.WriteAllBytes(pack, z.ToArray());
                CorrectionPacks.Import(pack);
                File.Delete(pack);
            }
            Assert.Equal(1, CorrectionPacks.Count);
            Assert.Equal("الثاني", Database.GetBody(Database.Seerah, 1));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Database.DataDir = old; try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void CorruptDatabaseIsMovedAsideWithoutOverwriting()
    {
        string old = Database.DataDir, dir = Path.Combine(Path.GetTempPath(), "thaghr-db-" + Guid.NewGuid().ToString("N"));
        try
        {
            Database.DataDir = dir;
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "thaghr.db.corrupt"), "older backup");
            File.WriteAllText(Path.Combine(dir, "thaghr.db"), new string('x', 4096));   // ليس ملف SQLite
            Assert.True(Database.TryInit());
            Assert.Equal("older backup", File.ReadAllText(Path.Combine(dir, "thaghr.db.corrupt")));
            Assert.Single(Directory.GetFiles(dir, "thaghr.db.corrupt-*"));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Database.DataDir = old; try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void RejectsPackWithTooManyFiles() =>
        Assert.Throws<InvalidDataException>(() => CorrectionPacks.Validate(
            Zip(Enumerable.Range(1, 201).Select(i => ($"kids/{i}.md", $"title: ق\norder: {i}\n---\nنص")).ToArray())));

    /// <summary>كان quiz.txt في حزمة يحل محل كل الأسئلة؛ الآن يحل محل أسئلة القصص المذكورة فيه فقط</summary>
    [Fact]
    public void PackQuizReplacesOnlyItsStories()
    {
        string old = Database.DataDir, dir = Path.Combine(Path.GetTempPath(), "thaghr-pack-" + Guid.NewGuid().ToString("N"));
        try
        {
            Database.DataDir = dir;
            Directory.CreateDirectory(Path.Combine(dir, "packs"));
            File.WriteAllText(Path.Combine(dir, "packs", "quiz.txt"), "@ prophets 3\n? سؤال مصحّح\n+ نعم\n- لا\n");
            Quiz.Reset();
            Assert.Equal("سؤال مصحّح", Assert.Single(Quiz.For("prophets", 3)).Text);
            Assert.Equal(3, Quiz.For("prophets", 1).Count);
        }
        finally { Database.DataDir = old; Quiz.Reset(); Directory.Delete(dir, true); }
    }

    [Fact]
    public void ImportShowsChangesAndCanBeDeclined()
    {
        string old = Database.DataDir, dir = Path.Combine(Path.GetTempPath(), "thaghr-pack-" + Guid.NewGuid().ToString("N"));
        try
        {
            Database.DataDir = dir;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "thaghr.db"), Array.Empty<byte>());
            Assert.True(Database.TryInit());
            string pack = Path.Combine(dir, "p.thaghr-pack");
            using (var z = Zip(("prophets/03-nuh.md", Good))) File.WriteAllBytes(pack, z.ToArray());
            List<string> shown = null;
            Assert.Equal(0, CorrectionPacks.Import(pack, c => { shown = c; return false; }));
            Assert.Equal("قصص الأنبياء: نوح", Assert.Single(shown));
            Assert.Equal(0, CorrectionPacks.Count);
            Assert.Equal(1, CorrectionPacks.Import(pack, _ => true));
            Assert.True(CorrectionPacks.IsFixed("prophets", 3));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Database.DataDir = old; try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void SearchFindsStoriesIgnoringDiacriticsAndHamza()
    {
        string old = Database.DataDir, dir = Path.Combine(Path.GetTempPath(), "thaghr-db-" + Guid.NewGuid().ToString("N"));
        try
        {
            Database.DataDir = dir;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "thaghr.db"), Array.Empty<byte>());
            Assert.True(Database.TryInit());
            Assert.Contains(Database.Search("ابراهيم"), r => r.Category == Database.Prophets && r.Title == "إبراهيم");
            Assert.Empty(Database.Search("ا"));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Database.DataDir = old; try { Directory.Delete(dir, true); } catch { } }
    }
}
