namespace Thaghr;

/// <summary>الصفحة الرئيسية «اليوم»: التاريخ الهجري والمواقيت، ذكر اليوم، قصة اليوم، أكمل القراءة، السبحة</summary>
public class HomeView : ScrollCanvas
{
    public record Link(string Label, Action Go);
    public record Section(string Title, string Body, string Note, Link Action, bool Big = false);

    List<Section> _sections = new();
    readonly List<(Rectangle R, Action Go)> _links = new();
    readonly List<(int Y, int H, Section S, int BodyH, int NoteH, int TitleH)> _layout = new();
    Font _title, _body, _big, _note, _link;
    int _hover = -1;
    // بكسلات عند ٩٦ DPI؛ تكبر مع الشاشة وحجم خط الواجهة مثل الخطوط
    int Pad => S(22);
    int Gap => S(16);
    int Inner => S(18);
    int MaxW => S(860);
    int LinkH => Math.Max(S(36), _link.Height + S(8));

    const TextFormatFlags Flags = TextFormatFlags.Right | TextFormatFlags.RightToLeft | TextFormatFlags.WordBreak |
                                  TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    public HomeView() { BuildFonts(); AccessibleName = "الصفحة الرئيسية"; }

    void BuildFonts()
    {
        foreach (var f in new[] { _title, _body, _big, _note, _link }) f?.Dispose();
        _title = Theme.Font(12f, FontStyle.Bold);
        _body = Theme.ReadingFont(13.5f);
        _big = Theme.Font(16.5f, FontStyle.Bold);
        _note = Theme.Font(10f);
        _link = Theme.Font(10.5f, FontStyle.Bold);
    }

    public void SetSections(List<Section> sections)
    {
        _sections = sections;
        BuildFonts();
        ResetScroll();
        Relayout();
        Invalidate();
    }

    int CardW => Math.Max(S(280), Math.Min(MaxW, Viewport.Width - 2 * Pad));
    int CardX => Viewport.X + (Viewport.Width - CardW) / 2;

    protected override void Relayout()
    {
        _layout.Clear();
        _accCache = null;
        int tw = CardW - 2 * Inner - 8, y = Pad;
        foreach (var s in _sections)
        {
            var bodyFont = s.Big ? _big : _body;
            int th = TextRenderer.MeasureText(s.Title, _title, new Size(tw, 1000), Flags).Height;
            int bh = string.IsNullOrEmpty(s.Body) ? 0 : TextRenderer.MeasureText(s.Body, bodyFont, new Size(tw, 5000), Flags).Height;
            int nh = string.IsNullOrEmpty(s.Note) ? 0 : TextRenderer.MeasureText(s.Note, _note, new Size(tw, 2000), Flags).Height;
            int h = Inner + th + (bh > 0 ? 8 + bh : 0) + (nh > 0 ? 8 + nh : 0) + (s.Action != null ? S(14) + LinkH : 0) + Inner;
            _layout.Add((y, h, s, bh, nh, th));
            y += h + Gap;
        }
        ContentHeight = y + Pad;
    }

    int LinkAt(Point p)
    {
        for (int i = 0; i < _links.Count; i++) if (_links[i].R.Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = LinkAt(e.Location);
        if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int h = LinkAt(e.Location);
        if (e.Button == MouseButtons.Left && h >= 0) _links[h].Go();
    }

    // قارئ الشاشة: كل بطاقة عنصر، و Enter ينفّذ زرها
    List<(string Name, Rectangle Bounds)> _accCache;   // يُفرَّغ مع كل تخطيط
    protected override IReadOnlyList<(string Name, Rectangle Bounds)> AccItems() => _accCache ??=
        _layout.Select(l => (string.Join(". ", new[] { l.S.Title, l.S.Body, l.S.Note, l.S.Action == null ? null : "زر: " + l.S.Action.Label }
                                .Where(t => !string.IsNullOrEmpty(t))), new Rectangle(CardX, l.Y, CardW, l.H))).ToList();

    protected override void AccActivate(int index)
    {
        if (index < _layout.Count) _layout[index].S.Action?.Go();
    }

    protected override void DrawContent(Graphics g)
    {
        _links.Clear();
        int w = CardW, x0 = CardX, tw = w - 2 * Inner - 8;
        using var card = new SolidBrush(Theme.Card);
        using var gold = new SolidBrush(Theme.Gold);
        using var border = new Pen(Theme.Border);
        foreach (var (y0, h, s, bh, nh, th) in _layout)
        {
            int top = y0 - ScrollY;
            var r = new Rectangle(x0, top, w, h);
            int y = top + Inner, x = r.X + Inner;
            Rectangle linkRect = Rectangle.Empty;
            if (s.Action != null)
            {
                int lw = TextRenderer.MeasureText(s.Action.Label, _link).Width + S(36);
                linkRect = new Rectangle(r.Right - Inner - lw - S(4), r.Bottom - Inner - LinkH, lw, LinkH);
                _links.Add((linkRect, s.Action.Go));
            }
            if (r.Bottom < 0 || r.Y > Height) continue;
            using (var path = Theme.RoundRect(r, 12)) { g.FillPath(card, path); g.DrawPath(border, path); }
            g.FillRectangle(gold, r.Right - S(5), r.Y + S(14), S(3), h - S(28));
            TextRenderer.DrawText(g, s.Title, _title, new Rectangle(x, y, tw, th), Theme.Gold, Flags);
            y += th;
            if (bh > 0) { y += 8; TextRenderer.DrawText(g, s.Body, s.Big ? _big : _body, new Rectangle(x, y, tw, bh), Theme.Text, Flags); y += bh; }
            if (nh > 0) { y += 8; TextRenderer.DrawText(g, s.Note, _note, new Rectangle(x, y, tw, nh), Theme.SubText, Flags); }
            if (s.Action != null)
            {
                bool hot = _links.Count - 1 == _hover;
                using var path = Theme.RoundRect(linkRect, Ui.Radius);
                using (var br = new SolidBrush(hot ? Palette.Mix(Theme.Accent, Theme.Text, 0.12) : Theme.Accent)) g.FillPath(br, path);
                TextRenderer.DrawText(g, s.Action.Label, _link, linkRect, Theme.OnAccent, Ui.RtlCenter);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) foreach (var f in new[] { _title, _body, _big, _note, _link }) f?.Dispose();
        base.Dispose(disposing);
    }
}
