namespace Thaghr;

/// <summary>يجمع كل قصص الأقسام الثلاثة (الأنبياء، البطولات، السيرة) في صيغة موحدة للقراءة</summary>
public static class StoryData
{
    public static StoryRow S(string section, int ord, string grp, string title, string subtitle, string body, string source)
        => new(section, ord, grp, title, subtitle, body, source);

    /// <summary>الترتيب التاريخي المعتمد (كما في خطة المحتوى)؛ الترتيب الدقيق لبعضهم غير مقطوع به</summary>
    public static readonly string[] ProphetOrder =
    {
        "آدم", "إدريس", "نوح", "هود", "صالح", "إبراهيم", "لوط", "إسماعيل", "إسحاق", "يعقوب", "يوسف", "أيوب", "شعيب",
        "موسى", "هارون", "ذو الكفل", "داود", "سليمان", "إلياس", "اليسع", "يونس", "زكريا", "يحيى", "عيسى", "محمد",
    };

    /// <summary>فصول السيرة الموسّعة تحل محل الملخصات القديمة فقط بعد اكتمالها كلها (حتى لا يظهر قسم ناقص)</summary>
    const int SeerahChaptersPlanned = 20;

    public static IEnumerable<StoryRow> All()
    {
        var files = ContentFiles.All().ToList();
        var prophetFiles = files.Where(f => f.Section == Database.Prophets).GroupBy(f => f.Title).ToDictionary(g => g.Key, g => g.First());
        foreach (var p in ProphetsData.All())
        {
            int ord = Array.IndexOf(ProphetOrder, p.Name) + 1;
            if (ord <= 0) ord = p.Ord;
            if (prophetFiles.TryGetValue(p.Name, out var f))
            {
                yield return S(Database.Prophets, ord, "", f.Title, f.Subtitle, f.Body, f.Sources);
                continue;
            }
            string lessons = "## الدروس وربطها بحياة الجندي والمسلم المعاصر\n" + p.Lessons;
            string narrative = ProphetsNarrative.Get(p.Name);
            // إن توفر سرد متصل نستعمله، وإلا بقيت الصيغة المركزة (للأنبياء الذين لم يُفصّل القرآن قصصهم)
            string body = narrative != null
                ? narrative + "\n\n" + lessons
                : "## نبذة تعريفية\n" + p.Intro + "\n\n" +
                  "## أبرز محطات الابتلاء والصبر\n" + p.Trials + "\n\n" +
                  "## المعجزات والآيات\n" + p.Miracles + "\n\n" + lessons;
            yield return S(Database.Prophets, ord, "", p.Name, p.Subtitle, body, p.Source);
        }

        foreach (var b in BattlesData.All()) yield return b;
        // الأرقام من ١٠٠ محجوزة لمواقف السيرة القصيرة أدناه (المفتاح section+ord فريد)
        var seerahFiles = files.Where(f => f.Section == Database.Seerah && f.Order < 100).OrderBy(f => f.Order).ToList();
        if (seerahFiles.Count >= SeerahChaptersPlanned)
            foreach (var f in seerahFiles) yield return S(Database.Seerah, f.Order, f.Group, f.Title, f.Subtitle, f.Body, f.Sources);
        else
            foreach (var s in SeerahData.All()) yield return s;
        foreach (var c in CompanionData.All()) yield return c;
        // قصص الأطفال المبسّطة (Content/kids)
        foreach (var f in files.Where(f => f.Section == Database.Kids).OrderBy(f => f.Order))
            yield return S(Database.Kids, f.Order, "", f.Title, f.Subtitle, f.Body, f.Sources);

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
