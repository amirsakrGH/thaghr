#if DEBUG
namespace Thaghr;

/// <summary>أداة تطوير فقط (لا تدخل نسخة Release): ترسم النوافذ إلى صور PNG وتكشف تداخل العناصر.
/// الاستخدام: Thaghr.exe --snap &lt;folder&gt;</summary>
static class UiSnapshot
{
    public static void Run(string dir)
    {
        Directory.CreateDirectory(dir);
        var report = new System.Text.StringBuilder();
        void Snap(Form f, string name)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-6000, -6000);
            f.ShowInTaskbar = false;
            f.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.Size));
            bmp.Save(Path.Combine(dir, name + ".png"));
            foreach (var line in Overlaps(f)) report.AppendLine(name + ": " + line);
            f.Close();
            f.Dispose();
        }
        foreach (var (name, form) in Targets()) Snap(form(), name);
        File.WriteAllText(Path.Combine(dir, "overlaps.txt"), report.Length == 0 ? "no overlaps\n" : report.ToString());
    }

    /// <summary>كل الأزواج المتجاورة الظاهرة التي تتقاطع حدودها (سبب تداخل التظليل)</summary>
    static IEnumerable<string> Overlaps(Control root)
    {
        var kids = root.Controls.Cast<Control>().Where(c => c.Visible).ToList();
        for (int i = 0; i < kids.Count; i++)
            for (int j = i + 1; j < kids.Count; j++)
                if (kids[i].Dock == DockStyle.None && kids[j].Dock == DockStyle.None && kids[i].Bounds.IntersectsWith(kids[j].Bounds))
                    yield return $"{Describe(kids[i])} {kids[i].Bounds} × {Describe(kids[j])} {kids[j].Bounds}";
        foreach (var k in kids) foreach (var s in Overlaps(k)) yield return s;
    }

    static string Describe(Control c) => c.GetType().Name + "«" + (c.Text.Length > 25 ? c.Text[..25] : c.Text) + "»";

    static IEnumerable<(string, Func<Form>)> Targets()
    {
        string[] pages = { "look", "remind", "prayer", "read", "system", "about" };
        foreach (var p in Palette.All)
        {
            var pal = p;
            foreach (var page in pages)
            {
                var pg = page;
                yield return ($"settings-{pal.Key}-{pg}", () => { Theme.P = pal; Theme.Scale = 1f; var f = new SettingsForm(); f.ShowPage(pg); return f; });
            }
            foreach (var sec in new[] { MainForm.Home, Database.Adhkar, Database.Prophets, Database.Seerah, MainForm.Tasbih })
            {
                var sc = sec;
                yield return ($"main-{pal.Key}-{sc}", () => { Theme.P = pal; Theme.Scale = 1f; var f = new MainForm(null); f.ShowSection(sc); return f; });
            }
        }
        foreach (var pal in new[] { Palette.Get("thaghr"), Palette.Get("raqq") })
        {
            var pp = pal;
            yield return ($"reader-{pp.Key}", () =>
            {
                Theme.P = pp; Theme.Scale = 1f;
                var f = new MainForm(null);
                f.ShowSection(Database.Seerah);
                f.GetType().GetMethod("OpenStory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(f, new object[] { 12, false, null });
                return f;
            });
        }
        // أسفل صفحتي القراءة والمواقيت (بطاقات الخطة ورمضان والعلامات)
        foreach (var (pg, y) in new[] { ("read", 900), ("read", 1500), ("prayer", 1100) })
        {
            var page = pg; var scrollY = y;
            yield return ($"settings-scrolled-{page}-{scrollY}", () =>
            {
                Theme.P = Palette.Get("layl"); Theme.Scale = 1f;
                var f = new SettingsForm();
                f.ShowPage(page);
                var content = (Panel)typeof(SettingsForm).GetField("_content", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(f);
                f.Shown += (_, _) => content.AutoScrollPosition = new Point(0, scrollY);
                return f;
            });
        }
        // الميزات الجديدة: فتح نتيجة بحث عند فقرتها، علامة فقرة، المفضلة بالعلامات، بطاقة خطة القراءة
        var openAt = typeof(MainForm).GetMethod("OpenAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        yield return ("feature-search-open", () =>
        {
            Theme.P = Palette.Get("thaghr"); Theme.Scale = 1f;
            var f = new MainForm(null);
            openAt.Invoke(f, new object[] { Database.Prophets, 3, new StoryReader.ReadFocus(Query: "فار التنور"), false });
            return f;
        });
        yield return ("feature-bookmark", () =>
        {
            Theme.P = Palette.Get("raqq"); Theme.Scale = 1f;
            Database.AddBookmark(Database.Prophets, 3, 0, Database.GetBody(Database.Prophets, 3).Split('\n')[1].Trim()[..60]);
            var f = new MainForm(null);
            var b = Database.Bookmarks().First();
            openAt.Invoke(f, new object[] { b.Section, b.Ord, new StoryReader.ReadFocus(Snippet: b.Snippet, Block: b.Block), false });
            return f;
        });
        yield return ("feature-favorites", () =>
        {
            Theme.P = Palette.Get("thaghr"); Theme.Scale = 1f;
            var f = new MainForm(null);
            f.ShowSection(MainForm.Favorites);
            foreach (var b in Database.Bookmarks()) Database.RemoveBookmark(b.Id);   // تنظيف بعد الرسم: لا نترك بيانات تجريبية
            return f;
        });
        yield return ("feature-plan-home", () =>
        {
            Theme.P = Palette.Get("sakina"); Theme.Scale = 1f;
            Settings.PlanEnabled = true; Settings.PlanStart = DateTime.Today.AddDays(-15).ToString("yyyy-MM-dd");
            var f = new MainForm(null);
            Settings.PlanEnabled = false; Settings.PlanStart = "";
            return f;
        });
        // محاكاة ١٢٥٪ و١٥٠٪: الخطوط تكبر كما تكبر مع DPI، والتخطيط يجب ألا يتداخل
        foreach (var scale in new[] { 1.25f, 1.5f })
            foreach (var page in pages)
            {
                var pg = page; var k = scale;
                yield return ($"settings-scale{(int)(k * 100)}-{pg}", () => { Theme.P = Palette.Get("thaghr"); Theme.Scale = k; var f = new SettingsForm(); f.ShowPage(pg); return f; });
            }
    }
}
#endif
