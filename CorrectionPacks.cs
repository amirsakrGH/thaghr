using System.IO.Compression;

namespace Thaghr;

/// <summary>
/// حزم التصحيح: ملف ‎.thaghr-pack (ملف zip بامتداد آخر) فيه ملفات قصص مصحّحة بنفس مجلدات Content:
///   prophets/03-nuh.md، seerah/12-badr.md، kids/05.md، وquiz.txt اختيارياً.
/// الملف المصحّح يحل محل نظيره المدمج (نفس القسم ونفس الرقم order). كل شيء يُتحقق منه قبل الحفظ.
/// </summary>
public static class CorrectionPacks
{
    public static string Dir => Path.Combine(Database.DataDir, "packs");
    static readonly string[] Sections = { "prophets", "seerah", "kids" };
    const long MaxPackBytes = 10_000_000, MaxEntryBytes = 1_000_000, MaxTotalBytes = 20_000_000;
    const int MaxEntries = 200;   // حزمة صغيرة مضغوطة قد تحوي آلاف الملفات المكررة فتملأ الذاكرة

    /// <summary>يتحقق من الحزمة كلها ويعيد ملفاتها (مسار آمن ← نص)، أو يرمي خطأ يشرح السبب. لا يكتب شيئاً</summary>
    public static Dictionary<string, string> Validate(Stream zip)
    {
        var files = new Dictionary<string, string>();
        var orders = new HashSet<(string, int)>();
        HashSet<(string, int)> embedded = null;
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read, leaveOpen: true);
        if (archive.Entries.Count > MaxEntries) throw new InvalidDataException("الحزمة فيها ملفات كثيرة جداً");
        long total = 0;
        foreach (var e in archive.Entries)
        {
            if (e.FullName.EndsWith('/')) continue;   // مجلد
            if (e.Length > MaxEntryBytes) throw new InvalidDataException($"الملف «{e.FullName}» كبير جداً");
            var parts = e.FullName.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            string text = ReadLimited(e);
            if ((total += text.Length * 2L) > MaxTotalBytes) throw new InvalidDataException("محتوى الحزمة كبير جداً");
            if (parts.Length == 1 && parts[0] == "quiz.txt")
            {
                if (Quiz.Parse(text).Count == 0) throw new InvalidDataException("ملف الأسئلة فارغ أو غير صالح");
                files["quiz.txt"] = text;
                continue;
            }
            // مسار بمجلد واحد معروف واسم ملف ‎.md فقط: لا «..» ولا مسارات أعمق (تمنع الكتابة خارج المجلد)
            if (parts.Length != 2 || !Sections.Contains(parts[0]) || !parts[1].EndsWith(".md") || parts[1].Contains(".."))
                throw new InvalidDataException($"ملف غير مسموح في الحزمة: «{e.FullName}»");
            var doc = ContentFiles.Parse(parts[0], text);
            if (doc == null)
                throw new InvalidDataException($"الملف «{e.FullName}» ينقصه العنوان أو الرقم (title / order) أو الفاصل ---");
            // رقمان متماثلان في قسم واحد، أو رقم بلا مكان له، كان يُفشل تعبئة المحتوى فلا يفتح البرنامج
            if (!orders.Add((doc.Section, doc.Order)))
                throw new InvalidDataException($"رقم القصة {doc.Order} مكرر في قسم «{doc.Section}» داخل الحزمة");
            if (doc.Section == Database.Prophets && !(embedded ??= ContentFiles.Embedded().Select(d => (d.Section, d.Order)).ToHashSet()).Contains((doc.Section, doc.Order)))
                throw new InvalidDataException($"لا توجد قصة نبي بالرقم {doc.Order} لتصحيحها («{e.FullName}»)");
            if (doc.Section == Database.Seerah && doc.Order >= 100)
                throw new InvalidDataException($"أرقام السيرة من ١٠٠ فما فوق محجوزة («{e.FullName}»)");
            files[parts[0] + "/" + Path.GetFileName(parts[1])] = text;
        }
        if (files.Count == 0) throw new InvalidDataException("الحزمة لا تحتوي أي ملف تصحيح");
        return files;
    }

    /// <summary>قراءة ملف من الحزمة بحد أقصى حقيقي (لا نثق بالحجم المكتوب في رأس الـ zip)</summary>
    static string ReadLimited(ZipArchiveEntry e)
    {
        using var src = e.Open();
        using var ms = new MemoryStream();
        var buf = new byte[81920];
        int n;
        while ((n = src.Read(buf, 0, buf.Length)) > 0)
        {
            if (ms.Length + n > MaxEntryBytes) throw new InvalidDataException($"الملف «{e.FullName}» كبير جداً");
            ms.Write(buf, 0, n);
        }
        return System.Text.Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length).TrimStart('﻿');
    }

    /// <summary>ما ستغيّره الحزمة، بعناوين القصص المدمجة (لعرضه على المستخدم قبل التثبيت)</summary>
    public static List<string> Describe(Dictionary<string, string> files)
    {
        var titles = StoryData.All().ToDictionary(s => (s.Section, s.Ord), s => s.Title);
        var list = new List<string>();
        foreach (var (rel, text) in files)
        {
            if (rel == "quiz.txt") { list.Add("أسئلة «اختبر نفسك» لـ " + ArabicText.Num(Quiz.Parse(text).Count) + " قصة"); continue; }
            var d = ContentFiles.Parse(rel.Split('/')[0], text);
            string name = SectionName(d.Section);
            list.Add(titles.TryGetValue((d.Section, d.Order), out var t) ? $"{name}: {t}" : $"{name}: {d.Title} (قصة جديدة)");
        }
        return list;
    }

    static string SectionName(string s) => s switch { "prophets" => "قصص الأنبياء", "seerah" => "السيرة", "kids" => "قصص الأطفال", _ => s };

    /// <summary>استيراد حزمة: تحقق كامل أولاً، ثم موافقة المستخدم على ما سيتغير، ثم حفظ الملفات، ثم إعادة تحميل المحتوى. يعيد ٠ إن رفض</summary>
    public static int Import(string path, Func<List<string>, bool> confirm = null)
    {
        if (new FileInfo(path).Length > MaxPackBytes) throw new InvalidDataException("الحزمة كبيرة جداً");
        Dictionary<string, string> files;
        using (var fs = File.OpenRead(path)) files = Validate(fs);
        if (confirm != null && !confirm(Describe(files))) return 0;
        // تصحيح سابق لنفس القصة باسم ملف آخر يُحذف، فلا يبقى ملفان بنفس الرقم
        foreach (var (rel, text) in files)
        {
            if (rel == "quiz.txt") continue;
            var sec = rel.Split('/')[0];
            int order = ContentFiles.Parse(sec, text).Order;
            string dir = Path.Combine(Dir, sec);
            if (!Directory.Exists(dir)) continue;
            foreach (var old in Directory.GetFiles(dir, "*.md"))
                if (Path.GetFileName(old) != Path.GetFileName(rel) && ContentFiles.Parse(sec, File.ReadAllText(old, System.Text.Encoding.UTF8))?.Order == order)
                    File.Delete(old);
        }
        foreach (var (rel, text) in files)
        {
            string target = Path.Combine(Dir, rel.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            // أسئلة حزمة سابقة تبقى: الجديدة تُلحق بعدها، والقصة المكررة يغلب فيها الأحدث (Quiz.Parse)
            string content = rel == "quiz.txt" && File.Exists(target) ? File.ReadAllText(target, System.Text.Encoding.UTF8) + "\n" + text : text;
            File.WriteAllText(target, content, System.Text.Encoding.UTF8);
        }
        Database.ReloadContent();
        Quiz.Reset();
        return files.Count;
    }

    public static void RemoveAll()
    {
        if (Directory.Exists(Dir)) Directory.Delete(Dir, recursive: true);
        Database.ReloadContent();
        Quiz.Reset();
    }

    public static int Count => Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*", SearchOption.AllDirectories).Length : 0;

    /// <summary>بصمة الملفات المثبتة (تتغير إن أضيف تصحيح أو حُذف) لتُعاد تعبئة المحتوى تلقائياً</summary>
    public static string Signature() => !Directory.Exists(Dir) ? "" :
        string.Join(";", Directory.GetFiles(Dir, "*", SearchOption.AllDirectories).OrderBy(f => f)
            .Select(f => { var i = new FileInfo(f); return $"{i.Name}:{i.Length}:{i.LastWriteTimeUtc.Ticks}"; }))
        is var s ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(s)))[..16] : "";   // string.GetHashCode يتغير بين التشغيلات

    /// <summary>ملفات القصص المصحّحة المثبتة (القسم من اسم المجلد)</summary>
    public static IEnumerable<ContentFiles.Doc> Docs()
    {
        foreach (var sec in Sections)
        {
            string dir = Path.Combine(Dir, sec);
            if (!Directory.Exists(dir)) continue;
            foreach (var f in Directory.GetFiles(dir, "*.md").OrderBy(f => f))
            {
                ContentFiles.Doc d = null;
                try { d = ContentFiles.Parse(sec, File.ReadAllText(f, System.Text.Encoding.UTF8)); }
                catch (Exception ex) { Log.Error("Pack " + f, ex); }
                if (d != null) yield return d;
            }
        }
    }

    /// <summary>قصة نصها من حزمة تصحيح مثبتة على هذا الجهاز (تُميَّز في القارئ)</summary>
    public static bool IsFixed(string section, int ord) => Docs().Any(d => d.Section == section && d.Order == ord);

    public static string QuizOverride()
    {
        string f = Path.Combine(Dir, "quiz.txt");
        return File.Exists(f) ? File.ReadAllText(f, System.Text.Encoding.UTF8) : null;
    }
}
