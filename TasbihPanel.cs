using System.Drawing.Drawing2D;

namespace Thaghr;

/// <summary>
/// السبحة: اضغط الدائرة أو المسطرة/Enter للعدّ. هدف يومي (٣٣ / ١٠٠ / ١٠٠٠ / مخصص)، عدّاد اليوم،
/// سلسلة الأيام المتتالية، وسجل آخر ٧ أيام. يُحفظ في جدول tasbih_daily (كل ١٠ تسبيحات وعند الإغلاق).
/// </summary>
public class TasbihPanel : Panel
{
    static readonly (string Text, string Dhikr)[] Dhikrs =
    {
        ("سبحان الله", "سُبْحَانَ اللَّهِ"),
        ("الحمد لله", "الْحَمْدُ لِلَّهِ"),
        ("الله أكبر", "اللَّهُ أَكْبَرُ"),
        ("لا إله إلا الله", "لَا إِلَهَ إِلَّا اللَّهُ"),
        ("أستغفر الله", "أَسْتَغْفِرُ اللَّهَ"),
        ("الصلاة على النبي ﷺ", "اللَّهُمَّ صَلِّ وَسَلِّمْ عَلَى نَبِيِّنَا مُحَمَّدٍ"),
    };
    static readonly int[] Goals = { 33, 100, 1000 };

    int _count, _dhikr, _goal, _unsaved, _today, _streak;
    int[] _week = new int[7];
    Rectangle _circle, _reset;
    Font _big, _mid, _small, _chip;
    readonly List<(Rectangle Rect, int Index, bool IsGoal)> _chips = new();
    readonly NumericUpDown _custom;

    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                   TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding;

    public TasbihPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        RightToLeft = RightToLeft.Yes;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleName = "السبحة: اضغط المسطرة للعدّ";
        _goal = int.TryParse(Database.GetSetting("tasbih_goal"), out var g) && g > 0 ? g : 100;
        _custom = new NumericUpDown { Minimum = 1, Maximum = 100000, Width = 90, Visible = false, RightToLeft = RightToLeft.No, AccessibleName = "هدف مخصص" };
        _custom.ValueChanged += (_, _) => { SetGoal((int)_custom.Value); };
        Controls.Add(_custom);
        Restyle();
        LoadStats();
    }

    public void Restyle()
    {
        foreach (var f in new[] { _big, _mid, _small, _chip }) f?.Dispose();
        _big = Theme.Font(48f, FontStyle.Bold);
        _mid = Theme.Font(13f, FontStyle.Bold);
        _small = Theme.Font(10.5f);
        _chip = Theme.Font(10f);
        BackColor = Theme.Bg;
        _custom.BackColor = Theme.Card;
        _custom.ForeColor = Theme.Text;
        _custom.Font = Theme.Font(10.5f);
        Invalidate();
    }

    void LoadStats()
    {
        _week = Database.TasbihHistory(7);
        _today = _week[^1];
        _streak = Database.Streak(Database.TasbihHistory(366), _goal);
    }

    void SetGoal(int g)
    {
        _goal = Math.Max(1, g);
        Database.SetSetting("tasbih_goal", _goal.ToString());
        Flush();
        LoadStats();
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Space || keyData == Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Increment(); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button != MouseButtons.Left) return;
        foreach (var (rect, index, isGoal) in _chips)
            if (rect.Contains(e.Location))
            {
                if (isGoal)
                {
                    bool custom = index == Goals.Length;
                    _custom.Visible = custom;
                    if (custom) { _custom.Value = Math.Clamp(_goal, 1, 100000); _custom.Focus(); }
                    else SetGoal(Goals[index]);
                }
                else _dhikr = index;
                _count = 0;
                Invalidate();
                return;
            }
        if (_reset.Contains(e.Location)) { _count = 0; Invalidate(); return; }
        if (_circle.Contains(e.Location)) Increment();
    }

    void Increment()
    {
        _count++;
        // قارئ الشاشة يعلن العدد الجديد
        AccessibleName = $"السبحة: {Dhikrs[_dhikr].Text}، العدد {_count}، اليوم {_today + 1} من {_goal}";
        AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
        _today++;
        _week[^1] = _today;
        if (++_unsaved >= 10) Flush();
        if (_today == _goal) { System.Media.SystemSounds.Asterisk.Play(); Flush(); LoadStats(); }
        Invalidate();
    }

    void Flush()
    {
        if (_unsaved == 0) return;
        try { Database.AddTasbih(_unsaved); } catch (Exception ex) { Log.Error("Tasbih", ex); }
        _unsaved = 0;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Bg);
        int cx = Width / 2, top = 20;

        _chips.Clear();
        DrawChips(g, Dhikrs.Select(d => d.Text).ToArray(), _dhikr, top, false);
        top += 50;
        int goalIdx = Array.IndexOf(Goals, _goal);
        var goalLabels = Goals.Select(x => "الهدف " + ArabicText.Num(x)).Append(goalIdx < 0 ? "مخصص: " + ArabicText.Num(_goal) : "مخصص").ToArray();
        var gr = DrawChips(g, goalLabels, goalIdx < 0 ? Goals.Length : goalIdx, top, true);
        _custom.Location = new Point(gr.X - _custom.Width - 10, top + 4);
        top += 56;

        // الدائرة: تقدّم اليوم نحو الهدف
        int d = Math.Clamp(Math.Min(Height - top - 150, Width - 80), 150, 300);
        _circle = new Rectangle(cx - d / 2, top, d, d);
        double progress = Math.Min(1.0, _today / (double)_goal);
        using (var br = new SolidBrush(Theme.Card)) g.FillEllipse(br, _circle);
        using (var pen = new Pen(Theme.Border, 10)) g.DrawEllipse(pen, Rectangle.Inflate(_circle, -6, -6));
        if (progress > 0)
            using (var pen = new Pen(Theme.Accent, 10) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(pen, Rectangle.Inflate(_circle, -6, -6), -90, (float)(360 * progress));
        TextRenderer.DrawText(g, ArabicText.Num(_count), _big, new Rectangle(_circle.X, _circle.Y + d / 2 - 64, d, 84), Theme.Text, Center);
        TextRenderer.DrawText(g, ArabicText.Display(Dhikrs[_dhikr].Dhikr), _small, new Rectangle(_circle.X + 20, _circle.Y + d / 2 + 20, d - 40, 56), Theme.Gold, Center | TextFormatFlags.WordBreak);

        int y = _circle.Bottom + 12;
        _reset = new Rectangle(cx - 60, y, 120, 34);
        using (var br = new SolidBrush(Theme.Card)) using (var path = Theme.RoundRect(_reset, Ui.Radius)) g.FillPath(br, path);
        TextRenderer.DrawText(g, "تصفير العدّاد", _small, _reset, Theme.Text, Center);
        y += 44;
        string stats = $"اليوم: {ArabicText.Num(_today)} / {ArabicText.Num(_goal)}" + (_today >= _goal ? " ✓" : "") +
                       $"     ·     السلسلة: {ArabicText.Num(_streak)} يوم";
        TextRenderer.DrawText(g, stats, _mid, new Rectangle(0, y, Width, 30), Theme.Text, Center);
        y += 38;
        DrawWeek(g, cx, y);
    }

    /// <summary>أعمدة صغيرة لآخر ٧ أيام (اليوم في أقصى اليسار لأن الزمن يتقدم يساراً في RTL)</summary>
    void DrawWeek(Graphics g, int cx, int y)
    {
        int bw = 26, gap = 12, total = 7 * bw + 6 * gap, h = 46;
        int max = Math.Max(_goal, _week.Max());
        string[] days = { "ح", "ن", "ث", "ر", "خ", "ج", "س" };
        for (int i = 0; i < 7; i++)
        {
            int x = cx + total / 2 - (i + 1) * bw - i * gap;
            int bh = _week[i] == 0 ? 2 : Math.Max(4, (int)(h * Math.Min(1.0, _week[i] / (double)max)));
            using (var br = new SolidBrush(_week[i] >= _goal ? Theme.Accent : Theme.Border))
                g.FillRectangle(br, x, y + h - bh, bw, bh);
            var day = DateTime.Today.AddDays(i - 6);
            TextRenderer.DrawText(g, days[(int)day.DayOfWeek], _chip, new Rectangle(x - 4, y + h + 2, bw + 8, 20), i == 6 ? Theme.Text : Theme.SubText, Center);
        }
    }

    /// <summary>يرسم صف أزرار في المنتصف ويعيد مستطيله (للمواقع المجاورة)</summary>
    Rectangle DrawChips(Graphics g, string[] labels, int selected, int y, bool isGoal)
    {
        int gap = 8, h = 36;
        var widths = labels.Select(l => TextRenderer.MeasureText(l, _chip).Width + 22).ToArray();
        int total = widths.Sum() + gap * (labels.Length - 1);
        int x = Width / 2 + total / 2;   // نبدأ من اليمين (RTL)
        for (int i = 0; i < labels.Length; i++)
        {
            x -= widths[i];
            var r = new Rectangle(x, y, widths[i], h);
            using (var br = new SolidBrush(Theme.Card)) using (var path = Theme.RoundRect(r, Ui.Radius)) g.FillPath(br, path);
            Ui.DrawSelection(g, r, i == selected, false);
            TextRenderer.DrawText(g, labels[i], _chip, r, Theme.Text, Center);
            _chips.Add((r, i, isGoal));
            x -= gap;
        }
        return new Rectangle(Width / 2 - total / 2, y, total, h);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Flush();
            foreach (var f in new[] { _big, _mid, _small, _chip }) f?.Dispose();
        }
        base.Dispose(disposing);
    }
}
