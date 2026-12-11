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
        GridCheck(dir, report);
        // قارئ الشاشة: ما يراه Narrator في كل واجهة (عدد العناصر وأول عنصرين)
        try
        {
            var mf = new MainForm(null) { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false };
            mf.Show(); Application.DoEvents();
            void Acc(string label, string field)
            {
                var c = (Control)typeof(MainForm).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(mf);
                var a = c.AccessibilityObject;
                report.AppendLine($"acc {label}: role={a.Role} items={a.GetChildCount()}");
                for (int i = 0; i < Math.Min(2, a.GetChildCount()); i++) report.AppendLine($"   [{i}] {a.GetChild(i).Role}: {a.GetChild(i).Name?[..Math.Min(80, a.GetChild(i).Name.Length)]}");
            }
            Acc("home", "_home");
            mf.ShowSection(Database.Prophets); Application.DoEvents(); Acc("index", "_grid");
            typeof(MainForm).GetMethod("OpenAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(mf, new object[] { Database.Prophets, 3, null, false });
            Application.DoEvents(); Acc("reader", "_reader");
            mf.ShowSection(Database.Adhkar); Application.DoEvents(); Acc("adhkar", "_view");
            mf.Close(); mf.Dispose();
        }
        catch (Exception ex) { report.AppendLine("acc: " + ex); }
        // طباعة فصل كامل إلى PDF (يتحقق أن الطباعة تعمل فعلاً)
        try
        {
            var mf = new MainForm(null);
            typeof(MainForm).GetMethod("OpenAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(mf, new object[] { Database.Prophets, 3, null, false });
            var reader = (StoryReader)typeof(MainForm).GetField("_reader", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(mf);
            reader.Print(-1, Path.Combine(Path.GetFullPath(dir), "print-nuh.pdf"));
            mf.Dispose();
        }
        catch (Exception ex) { report.AppendLine("print: " + ex.Message); }
        File.WriteAllText(Path.Combine(dir, "overlaps.txt"), report.Length == 0 ? "no overlaps\n" : report.ToString());
    }

    /// <summary>بطاقات الفهارس في كل الأقسام × أحجام النافذة × مقاييس الخط × السمات: أي نص يخرج عن بطاقته يُسجَّل</summary>
    static void GridCheck(string dir, System.Text.StringBuilder report)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var sections = new[] { Database.Prophets, Database.Seerah, Database.Battles, Database.Companion, Database.Kids };
        var sizes = new[] { new Size(900, 560), new Size(1280, 720), new Size(1366, 768), new Size(1920, 1080) };
        var scales = new[] { 0.9f, 1f, 1.25f, 1.5f, 1.75f };
        int checks = 0, ellipsis = 0;
        foreach (var scale in scales)
            foreach (var size in sizes)
            {
                Theme.P = Palette.Get(new[] { "thaghr", "raqq", "sakina", "layl" }[checks % 4]);
                Theme.Scale = scale;
                bool kids = Settings.KidsMode;
                Settings.KidsMode = true;
                var mf = new MainForm(null) { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false, Size = size };
                Settings.KidsMode = kids;
                mf.Show(); Application.DoEvents();
                var grid = (StoryGrid)typeof(MainForm).GetField("_grid", flags)!.GetValue(mf);
                foreach (var sec in sections)
                {
                    mf.ShowSection(sec); Application.DoEvents();
                    checks++;
                    var tl = (TitleLabel)typeof(MainForm).GetField("_title", flags)!.GetValue(mf);
                    int need = TextRenderer.MeasureText(tl.Text, tl.Font).Width;
                    if (tl.Width < tl.Parent.Width - 2) report.AppendLine($"title {sec} {size.Width}x{size.Height} x{scale}: label not docked (width {tl.Width})");
                    else if (tl.Width - tl.Reserve - 22 < Math.Min(need, 120)) report.AppendLine($"title {sec} {size.Width}x{size.Height} x{scale}: only {tl.Width - tl.Reserve - 22}px for «{tl.Text}»");
                    foreach (var p in grid.LayoutProblems())
                        if (p.StartsWith("ellipsis")) { ellipsis++; report.AppendLine($"grid {sec} {size.Width}x{size.Height} x{scale}: {p}"); }
                        else report.AppendLine($"grid {sec} {size.Width}x{size.Height} x{scale}: {p}");
                    bool shot = sec is "seerah" or "prophets" && (scale is 1f or 1.75f) && size.Width is 900 or 1366;
                    if (shot)
                    {
                        using var bmp = new Bitmap(mf.Width, mf.Height);
                        mf.DrawToBitmap(bmp, new Rectangle(Point.Empty, mf.Size));
                        bmp.Save(Path.Combine(dir, $"grid-{sec}-{size.Width}-x{(int)(scale * 100)}.png"));
                    }
                }
                // نص أطول من أي محتوى حقيقي: يجب أن يُختصر بـ «…» داخل البطاقة لا أن يخرج منها
                string longText = string.Concat(Enumerable.Repeat("عنوان طويل جداً للتجربة ", 12));
                grid.SetItems(new List<IndexItem> { new(1, "", longText, "عليه السلام", longText, true, false, true, 12, 0.4), new(2, "", "نوح", "", "قصير", false, true) });
                Application.DoEvents();
                foreach (var p in grid.LayoutProblems().Where(p => !p.StartsWith("ellipsis")))
                    report.AppendLine($"grid long-text {size.Width}x{size.Height} x{scale}: {p}");
                if (scale == 1.75f && size.Width == 900)
                {
                    using var bmp = new Bitmap(mf.Width, mf.Height);
                    mf.DrawToBitmap(bmp, new Rectangle(Point.Empty, mf.Size));
                    bmp.Save(Path.Combine(dir, "grid-longtext-900-x175.png"));
                }
                mf.Close(); mf.Dispose();
            }
        Theme.Scale = 1f;
        report.AppendLine($"grid: {checks} section views checked, {ellipsis} cards shortened with … (tooltip shows full text)");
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
        yield return ("feature-kids", () =>
        {
            Theme.P = Palette.Get("raqq"); Theme.Scale = 1f; Settings.KidsMode = true;
            var f = new MainForm(null);
            openAt.Invoke(f, new object[] { Database.Kids, 14, null, false });
            Settings.KidsMode = false;
            return f;
        });
        yield return ("feature-quiz", () => { Theme.P = Palette.Get("thaghr"); return new QuizForm("نوح", Quiz.For(Database.Prophets, 3)); });
        yield return ("feature-plan-home", () =>
        {
            Theme.P = Palette.Get("sakina"); Theme.Scale = 1f;
            Settings.PlanEnabled = true; Settings.QuranWird = true; Settings.PlanStart = DateTime.Today.AddDays(-15).ToString("yyyy-MM-dd");
            var f = new MainForm(null);
            Settings.PlanEnabled = false; Settings.QuranWird = false; Settings.PlanStart = "";
            return f;
        });
        // القارئ والرئيسية عند ١٥٠٪ و٢٠٠٪: أزرار الشريط والتنقل تكبر مع الخط فلا يُقص نصها
        foreach (var scale in new[] { 1.5f, 2f })
        {
            var k = scale;
            yield return ($"reader-x{(int)(k * 100)}", () =>
            {
                Theme.P = Palette.Get("thaghr"); Theme.Scale = k;
                var f = new MainForm(null);
                f.ShowSection(Database.Seerah);
                f.GetType().GetMethod("OpenStory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(f, new object[] { 12, false, null });
                return f;
            });
            yield return ($"home-x{(int)(k * 100)}", () => { Theme.P = Palette.Get("thaghr"); Theme.Scale = k; var f = new MainForm(null); f.ShowSection(MainForm.Home); return f; });
        }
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
