namespace Thaghr;

/// <summary>
/// المحتوى الطويل (قصص الأنبياء الموسّعة وفصول السيرة) في ملفات Markdown داخل مجلد Content،
/// مدمجة في الـ EXE (لا تُقرأ من القرص). صيغة الملف:
/// <code>
/// title: نوح
/// subtitle: شيخ المرسلين وأول الرسل إلى أهل الأرض
/// group: العهد المكي          (اختياري، للسيرة)
/// order: 3
/// sources: القرآن الكريم؛ تفسير ابن كثير؛ …
/// ---
/// ## الفصل الأول …
/// </code>
/// يسهل على المراجع الشرعي تصحيح النص دون لمس الكود.
/// </summary>
public static class ContentFiles
{
    public record Doc(string Section, int Order, string Title, string Subtitle, string Group, string Sources, string Body);

    /// <summary>المحتوى المدمج، وكل ملف من حزم التصحيح يحل محل نظيره (نفس القسم ونفس الرقم)</summary>
    public static IEnumerable<Doc> All()
    {
        // ملفان مثبتان بنفس الرقم لا يُسقطان البرنامج: آخرهما (بترتيب الاسم) هو المعتمد
        var packs = new Dictionary<(string, int), Doc>();
        foreach (var d in CorrectionPacks.Docs()) packs[(d.Section, d.Order)] = d;
        foreach (var d in Embedded()) yield return packs.Remove((d.Section, d.Order), out var fix) ? fix with { Title = d.Section == Database.Prophets ? d.Title : fix.Title } : d;
        foreach (var extra in packs.Values) yield return extra;   // ملف جديد بلا نظير مدمج
    }

    public static IEnumerable<Doc> Embedded()
    {
        var asm = typeof(ContentFiles).Assembly;
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Thaghr.Content.") && n.EndsWith(".md")).OrderBy(n => n))
        {
            Doc d = null;
            try
            {
                using var st = asm.GetManifestResourceStream(name);
                using var rd = new StreamReader(st, System.Text.Encoding.UTF8);
                d = Parse(SectionOf(name), rd.ReadToEnd());
            }
            catch (Exception ex) { Log.Error("Content " + name, ex); }
            if (d != null) yield return d;
        }
    }

    /// <summary>«Thaghr.Content.prophets\03-nuh.md» ← prophets</summary>
    static string SectionOf(string resource) => resource["Thaghr.Content.".Length..].Split('\\', '/')[0];

    public static Doc Parse(string section, string text)
    {
        text = text.Replace("\r\n", "\n").TrimStart('﻿');
        int sep = text.IndexOf("\n---\n", StringComparison.Ordinal);
        if (sep < 0) return null;
        var meta = text[..sep].Split('\n')
            .Select(l => l.Split(':', 2)).Where(p => p.Length == 2)
            .ToDictionary(p => p[0].Trim(), p => p[1].Trim());
        string Get(string k) => meta.GetValueOrDefault(k, "");
        int.TryParse(Get("order"), out int order);
        string title = Get("title");
        if (title.Length == 0 || order <= 0) return null;
        return new Doc(section, order, title, Get("subtitle"), Get("group"), Get("sources"), text[(sep + 5)..].Trim());
    }
}
