using System.Drawing.Drawing2D;

namespace GundiBatout;

/// <summary>سبحة إلكترونية: اضغط الدائرة (أو المسطرة) للعدّ؛ الهدف ٣٣ / ١٠٠ / ١٠٠٠ والحفظ في الإعدادات</summary>
public class TasbihPanel : Panel
{
    static readonly (string Text, string Dhikr)[] Dhikrs =
    {
        ("سبحان الله", "سُبْحَانَ اللَّهِ"),
        ("الحمد لله", "الْحَمْدُ لِلَّهِ"),
        ("الله أكبر", "اللَّهُ أَكْبَرُ"),
        ("لا إله إلا الله", "لَا إِلَهَ إِلَّا اللَّهُ"),
        ("أستغفر الله", "أَسْتَغْفِرُ اللَّهَ"),
        ("اللهم صل على محمد", "اللَّهُمَّ صَلِّ وَسَلِّمْ عَلَى نَبِيِّنَا مُحَمَّدٍ"),
    };
    static readonly int[] Targets = { 33, 100, 1000 };

    int _count, _dhikr, _targetIdx, _total;
    Rectangle _circle, _reset;
    readonly Font _big = Theme.Font(54f, FontStyle.Bold);
    readonly Font _mid = Theme.Font(22f, FontStyle.Bold);
    readonly Font _small = Theme.Font(11.5f);
    readonly Font _chip = Theme.Font(10f);
    readonly List<(Rectangle Rect, int Index, bool IsTarget)> _chips = new();

    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                   TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding;

    public TasbihPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Bg;
        Cursor = Cursors.Hand;
        int.TryParse(Database.GetSetting("tasbih_total"), out _total);
        TabStop = true;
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
        foreach (var (rect, index, isTarget) in _chips)
            if (rect.Contains(e.Location))
            {
                if (isTarget) _targetIdx = index; else _dhikr = index;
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
        _total++;
        if (_total % 10 == 0) Database.SetSetting("tasbih_total", _total.ToString());
        if (_count == Targets[_targetIdx]) System.Media.SystemSounds.Asterisk.Play();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Bg);

        int cx = Width / 2;
        int top = 24;

        // اختيار الذكر
        _chips.Clear();
        DrawChips(g, Dhikrs.Select(d => d.Text).ToArray(), _dhikr, top, false);
        top += 52;
        DrawChips(g, Targets.Select(t => t.ToString()).ToArray(), _targetIdx, top, true);
        top += 62;

        // الدائرة
        int d = Math.Min(Height - top - 90, Math.Min(Width - 80, 340));
        d = Math.Max(d, 160);
        _circle = new Rectangle(cx - d / 2, top, d, d);
        double progress = Math.Min(1.0, _count / (double)Targets[_targetIdx]);
        using (var br = new SolidBrush(Theme.Card)) g.FillEllipse(br, _circle);
        using (var pen = new Pen(Theme.CardHover, 10)) g.DrawEllipse(pen, Rectangle.Inflate(_circle, -6, -6));
        if (progress > 0)
            using (var pen = new Pen(Theme.Gold, 10) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(pen, Rectangle.Inflate(_circle, -6, -6), -90, (float)(360 * progress));

        TextRenderer.DrawText(g, _count.ToString(), _big, new Rectangle(_circle.X, _circle.Y + d / 2 - 60, d, 80), Theme.Text, Center);
        TextRenderer.DrawText(g, Dhikrs[_dhikr].Dhikr, _small, new Rectangle(_circle.X + 20, _circle.Y + d / 2 + 24, d - 40, 60), Theme.Gold, Center | TextFormatFlags.WordBreak);

        int y = _circle.Bottom + 16;
        _reset = new Rectangle(cx - 60, y, 120, 36);
        using (var br = new SolidBrush(Theme.Card)) using (var path = Theme.RoundRect(_reset, 10)) g.FillPath(br, path);
        TextRenderer.DrawText(g, "تصفير", _small, _reset, Theme.Text, Center);
        TextRenderer.DrawText(g, "إجمالي ما سبّحت: " + _total, _small, new Rectangle(0, y + 42, Width, 28), Theme.SubText, Center);
    }

    void DrawChips(Graphics g, string[] labels, int selected, int y, bool isTarget)
    {
        int gap = 8, h = 36;
        var widths = labels.Select(l => TextRenderer.MeasureText(l, _chip).Width + 20).ToArray();
        int total = widths.Sum() + gap * (labels.Length - 1);
        int x = Width / 2 + total / 2;   // نبدأ من اليمين (RTL)
        for (int i = 0; i < labels.Length; i++)
        {
            x -= widths[i];
            var r = new Rectangle(x, y, widths[i], h);
            bool on = i == selected;
            using (var br = new SolidBrush(on ? Theme.Gold : Theme.Card)) using (var path = Theme.RoundRect(r, 12)) g.FillPath(br, path);
            TextRenderer.DrawText(g, labels[i], _chip, r, on ? Color.FromArgb(13, 22, 38) : Theme.Text, Center);
            _chips.Add((r, i, isTarget));
            x -= gap;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Database.SetSetting("tasbih_total", _total.ToString());
            _big.Dispose(); _mid.Dispose(); _small.Dispose(); _chip.Dispose();
        }
        base.Dispose(disposing);
    }
}
