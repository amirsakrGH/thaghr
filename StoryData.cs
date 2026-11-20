namespace GundiBatout;

/// <summary>يجمع كل قصص الأقسام الثلاثة (الأنبياء، البطولات، السيرة) في صيغة موحدة للقراءة</summary>
public static class StoryData
{
    public static StoryRow S(string section, int ord, string grp, string title, string subtitle, string body, string source)
        => new(section, ord, grp, title, subtitle, body, source);

    public static IEnumerable<StoryRow> All()
    {
        foreach (var p in ProphetsData.All())
        {
            string lessons = "## الدروس وربطها بحياة الجندي والمسلم المعاصر\n" + p.Lessons;
            string narrative = ProphetsNarrative.Get(p.Name);
            // إن توفر سرد متصل نستعمله، وإلا بقيت الصيغة المركزة (للأنبياء الذين لم يُفصّل القرآن قصصهم)
            string body = narrative != null
                ? narrative + "\n\n" + lessons
                : "## نبذة تعريفية\n" + p.Intro + "\n\n" +
                  "## أبرز محطات الابتلاء والصبر\n" + p.Trials + "\n\n" +
                  "## المعجزات والآيات\n" + p.Miracles + "\n\n" + lessons;
            yield return S(Database.Prophets, p.Ord, "", p.Name, p.Subtitle, body, p.Source);
        }

        foreach (var b in BattlesData.All()) yield return b;
        foreach (var s in SeerahData.All()) yield return s;
        foreach (var c in CompanionData.All()) yield return c;

        // مواقف قصيرة قديمة في الأخلاق النبوية تُحفظ كمجموعة أخيرة ضمن السيرة
        string[] keep = { "وصية الجيش", "الرفق بالأعرابي", "الشورى في بدر", "الشجاعة", "الوفاء بالعهد", "ثمامة", "اختيار الأيسر", "الرحمة بالأطفال" };
        int n = 100;
        foreach (var r in SeedData.All())
        {
            if (r.Category != Database.Seerah || !keep.Any(k => r.Title.StartsWith(k))) continue;
            string[] parts = r.Title.Split(" — ", 2);
            yield return S(Database.Seerah, n++, "مواقف وأخلاق نبوية", parts[0], parts.Length > 1 ? parts[1] : "", r.Body, r.Source);
        }
    }
}
