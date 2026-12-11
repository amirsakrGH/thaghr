namespace Thaghr;

/// <summary>أسئلة «اختبر نفسك» من Content/quiz.txt (مدمج في البرنامج)</summary>
public static class Quiz
{
    public record Question(string Text, string[] Options, int Correct);

    static Dictionary<(string, int), List<Question>> _all;

    public static List<Question> For(string section, int ord) =>
        (_all ??= Load()).GetValueOrDefault((section, ord)) ?? new List<Question>();

    /// <summary>الأسئلة المدمجة، وأسئلة الحزم تحل محل أسئلة القصص المذكورة فيها فقط</summary>
    static Dictionary<(string, int), List<Question>> Load()
    {
        var all = Parse(ReadResource());
        string fix = CorrectionPacks.QuizOverride();
        if (fix != null) foreach (var (k, v) in Parse(fix)) all[k] = v;
        return all;
    }

    /// <summary>بعد تثبيت حزمة تصحيح فيها أسئلة</summary>
    public static void Reset() => _all = null;

    static string ReadResource()
    {
        using var st = typeof(Quiz).Assembly.GetManifestResourceStream("Thaghr.quiz.txt");
        if (st == null) return "";
        using var r = new StreamReader(st, System.Text.Encoding.UTF8);
        return r.ReadToEnd();
    }

    /// <summary>«@ section ord»، «? سؤال»، «+ صحيح»، «- خطأ». سؤال بلا إجابة صحيحة واحدة يُهمل</summary>
    public static Dictionary<(string, int), List<Question>> Parse(string text)
    {
        var all = new Dictionary<(string, int), List<Question>>();
        List<Question> current = null;
        string q = null;
        var opts = new List<string>();
        int correct = -1, corrects = 0;
        void Flush()
        {
            if (current != null && q != null && corrects == 1 && opts.Count >= 2) current.Add(new(q, opts.ToArray(), correct));
            q = null; opts.Clear(); correct = -1; corrects = 0;
        }
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line.StartsWith('@'))
            {
                Flush();
                var p = line[1..].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                current = p.Length == 2 && int.TryParse(p[1], out int ord) ? (all[(p[0], ord)] = new List<Question>()) : null;
            }
            else if (line.StartsWith('?')) { Flush(); q = line[1..].Trim(); }
            else if (line.StartsWith('+')) { correct = opts.Count; corrects++; opts.Add(line[1..].Trim()); }
            else if (line.StartsWith('-')) opts.Add(line[1..].Trim());
        }
        Flush();
        return all;
    }
}

/// <summary>نافذة الاختبار: الخيارات بترتيب عشوائي، ثم «تحقّق» يلوّن الإجابات ويعرض النتيجة</summary>
public class QuizForm : Form
{
    readonly List<(Quiz.Question Q, RadioButton[] Buttons, int[] Order, Label Mark)> _rows = new();
    readonly Label _score;
    readonly Font _font = Theme.ReadingFont(12f), _bold = Theme.ReadingFont(12.5f, FontStyle.Bold), _small = Theme.Font(10.5f);

    public QuizForm(string title, List<Quiz.Question> questions)
    {
        Text = "اختبر نفسك — " + title;
        Icon = Theme.AppIcon;
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = _small;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;

        var stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(20), BackColor = Theme.Bg };
        var rnd = new Random();
        int n = 0;
        foreach (var q in questions)
        {
            stack.Controls.Add(new Label { Text = $"{ArabicText.Num(++n)}. {ArabicText.Display(q.Text)}", Font = _bold, ForeColor = Theme.Gold, AutoSize = true, MaximumSize = new Size(560, 0), Margin = new Padding(0, 10, 0, 4), UseMnemonic = false });
            var group = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, BackColor = Theme.Bg, Margin = new Padding(12, 0, 0, 0) };
            var order = Enumerable.Range(0, q.Options.Length).OrderBy(_ => rnd.Next()).ToArray();
            var buttons = order.Select(i => new RadioButton
            {
                Text = ArabicText.Display(q.Options[i]), Font = _font, ForeColor = Theme.Text, AutoSize = true, MaximumSize = new Size(540, 0),
                RightToLeft = RightToLeft.Yes, UseMnemonic = false, Margin = new Padding(0, 2, 0, 2),
            }).ToArray();
            group.Controls.AddRange(buttons);
            stack.Controls.Add(group);
            var mark = new Label { AutoSize = true, Font = _small, ForeColor = Theme.SubText, MaximumSize = new Size(540, 0), UseMnemonic = false };
            stack.Controls.Add(mark);
            _rows.Add((q, buttons, order, mark));
        }

        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(16, 12, 16, 12), BackColor = Theme.Sidebar, FlowDirection = FlowDirection.RightToLeft };
        var check = new UiButton("تحقّق", primary: true);
        var close = new UiButton("إغلاق");
        _score = new Label { AutoSize = true, Font = _bold, ForeColor = Theme.Text, Margin = new Padding(16, 8, 0, 0), UseMnemonic = false };
        check.Click += (_, _) => Check();
        close.Click += (_, _) => Close();
        bar.Controls.AddRange(new Control[] { check, close, _score });
        Controls.Add(stack);
        Controls.Add(bar);
        ClientSize = new Size(620, Math.Min(640, 120 + questions.Count * 170));
    }

    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) Close(); }

    void Check()
    {
        int right = 0;
        foreach (var (q, buttons, order, mark) in _rows)
        {
            int chosen = Array.FindIndex(buttons, b => b.Checked);
            bool ok = chosen >= 0 && order[chosen] == q.Correct;
            if (ok) right++;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].ForeColor = order[i] == q.Correct ? Theme.Success : i == chosen ? Theme.Gold : Theme.SubText;
            mark.Text = ok ? "✓ أحسنت" : chosen < 0 ? "لم تُجب: الصحيح «" + ArabicText.Display(q.Options[q.Correct]) + "»" : "✗ الصحيح «" + ArabicText.Display(q.Options[q.Correct]) + "»";
            mark.ForeColor = ok ? Theme.Success : Theme.SubText;
        }
        _score.Text = $"النتيجة: {ArabicText.Num(right)} من {ArabicText.Num(_rows.Count)}" + (right == _rows.Count ? " — ممتاز! 🌟" : "");
        _score.AccessibleName = _score.Text;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _font.Dispose(); _bold.Dispose(); _small.Dispose(); }
        base.Dispose(disposing);
    }
}
