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
        yield return ("settings", () => new SettingsForm());
        yield return ("main", () => new MainForm(null));
    }
}
#endif
