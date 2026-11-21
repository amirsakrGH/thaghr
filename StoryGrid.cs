using System.Drawing.Drawing2D;

namespace Thaghr;

public record IndexItem(int Ord, string Group, string Title, string Caption, string Subtitle, bool Read, bool Last, bool Fav = false, int Minutes = 0, double Pct = 0);

/// <summary>فهرس القصص (أنبياء/بطولات/سيرة): بطاقات متجاوبة مع عناوين مجموعات، تتغير الأعمدة حسب عرض النافذة فلا تتداخل</summary>
public class StoryGrid : ScrollCanvas
{
    const int Pad = 24, Gap = 16, CardH = 176, MinCardW = 210, HeaderH = 46;

    List<IndexItem> _items = new();

    protected override IReadOnlyList<(string Name, Rectangle Bounds)> AccItems() =>
        _cards.Select(c =>
        {
            var it = _items[c.Index];
            var parts = new List<string> { it.Title, it.Caption, it.Subtitle };
            if (it.Read) parts.Add("مقروءة");
            else if (it.Pct > 0.01) parts.Add($"قرأت {Math.Round(it.Pct * 100)} بالمئة");
            if (it.Minutes > 0) parts.Add($"نحو {it.Minutes} {(it.Minutes <= 10 ? "دقائق" : "دقيقة")}");
            if (it.Fav) parts.Add("في المفضلة");
            return (string.Join(". ", parts.Where(p => !string.IsNullOrEmpty(p))), c.R);
        }).ToList();

    protected override void AccActivate(int index) { if (index < _items.Count) Selected?.Invoke(_items[index]); }
    readonly List<(Rectangle R, int Index)> _cards = new();
    readonly List<(Rectangle R, string Text)> _headers = new();
    int _hover = -1;

    readonly Font _titleFont = Theme.Font(15f, FontStyle.Bold);
    readonly Font _capFont = Theme.Font(9.5f);
    readonly Font _subFont = Theme.Font(10f, FontStyle.Bold);
    readonly Font _numFont = Theme.Font(9f, FontStyle.Bold);
    readonly Font _hdrFont = Theme.Font(13f, FontStyle.Bold);

    public event Action<IndexItem> Selected;
    /// <summary>نقر يمين على بطاقة (لقائمة: مقروء / مفضلة)</summary>
    public event Action<IndexItem, Point> ContextRequested;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public string EmptyText { get; set; } = "";

    const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                   TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    public void SetItems(List<IndexItem> items, int scrollToOrd = -1)
    {
        _items = items;
        _hover = -1;
        ResetScroll();
        Relayout();
        if (scrollToOrd >= 0)
        {
            int idx = items.FindIndex(i => i.Ord == scrollToOrd);
            var hit = _cards.FirstOrDefault(c => c.Index == idx);
            if (idx >= 0 && hit.R.Height > 0) ScrollTo(hit.R.Y - Height / 3);
        }
        Invalidate();
    }

    protected override void Relayout()
    {
        _cards.Clear();
        _headers.Clear();
        var vp = Viewport;
        int usable = Math.Max(MinCardW, vp.Width - 2 * Pad);
        int cols = Math.Max(1, (usable + Gap) / (MinCardW + Gap));
        int cardW = (usable - (cols - 1) * Gap) / cols;
        int y = Pad;
        string group = null;
        int col = 0;
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            if (it.Group != group && !string.IsNullOrEmpty(it.Group))
            {
                if (col != 0) { y += CardH + Gap; col = 0; }
                _headers.Add((new Rectangle(vp.X + Pad, y, usable, HeaderH), it.Group));
                y += HeaderH + 8;
                group = it.Group;
            }
            // أول بطاقة في أقصى اليمين (RTL)
            int x = vp.X + Pad + (cols - 1 - col) * (cardW + Gap);
            _cards.Add((new Rectangle(x, y, cardW, CardH), i));
            if (++col == cols) { col = 0; y += CardH + Gap; }
        }
        if (col != 0) y += CardH + Gap;
        ContentHeight = _items.Count == 0 ? 0 : y + Pad - Gap;
    }

    int HitTest(Point p)
    {
        var pt = new Point(p.X, p.Y + ScrollY);
        foreach (var (r, idx) in _cards) if (r.Contains(pt)) return idx;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover != -1) { _hover = -1; Invalidate(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int h = HitTest(e.Location);
        if (h < 0) return;
        if (e.Button == MouseButtons.Left) Selected?.Invoke(_items[h]);
        else if (e.Button == MouseButtons.Right) ContextRequested?.Invoke(_items[h], PointToScreen(e.Location));
    }

    protected override void DrawContent(Graphics g)
    {
        if (_items.Count == 0 && EmptyText.Length > 0)
            TextRenderer.DrawText(g, EmptyText, _titleFont, ClientRectangle, Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);
        foreach (var (r, text) in _headers)
        {
            var rr = new Rectangle(r.X, r.Y - ScrollY, r.Width, r.Height);
            if (rr.Bottom < 0 || rr.Y > Height) continue;
            using (var pen = new Pen(Color.FromArgb(90, Theme.Gold), 1))
                g.DrawLine(pen, rr.X, rr.Bottom - 4, rr.Right, rr.Bottom - 4);
            TextRenderer.DrawText(g, text, _hdrFont, new Rectangle(rr.X, rr.Y, rr.Width, rr.Height - 6), Theme.Gold,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        foreach (var (cr, idx) in _cards)
        {
            var r = new Rectangle(cr.X, cr.Y - ScrollY, cr.Width, cr.Height);
            if (r.Bottom < 0 || r.Y > Height) continue;
            var it = _items[idx];
            bool hot = idx == _hover;

            using (var path = Theme.RoundRect(r, 14))
            {
                using (var br = new SolidBrush(hot ? Theme.CardHover : Theme.Card)) g.FillPath(br, path);
                using var pen = new Pen(it.Last || hot ? Theme.Accent : Theme.Border, hot || it.Last ? 2f : 1.2f);
                g.DrawPath(pen, path);
            }

            DrawEmblem(g, r.X + r.Width / 2, r.Y + 28, hot ? Theme.CardHover : Theme.Card, hot);

            int y = r.Y + 48;
            TextRenderer.DrawText(g, it.Title, _titleFont, new Rectangle(r.X + 10, y, r.Width - 20, 66), Theme.Text, Center | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            y += 66;
            if (!string.IsNullOrEmpty(it.Caption))
                TextRenderer.DrawText(g, it.Caption, _capFont, new Rectangle(r.X + 10, y - 4, r.Width - 20, 18), Theme.SubText, Center | TextFormatFlags.SingleLine);
            if (!string.IsNullOrEmpty(it.Subtitle))
                TextRenderer.DrawText(g, it.Subtitle, _subFont, new Rectangle(r.X + 10, r.Bottom - 40, r.Width - 20, 30), Theme.Gold, Center | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(g, it.Ord < 100 ? ArabicText.Num(it.Ord) : "", _numFont, new Rectangle(r.Right - 36, r.Y + 8, 28, 18), Theme.SubText, Center);
            if (it.Fav)
                TextRenderer.DrawText(g, "★", _hdrFont, new Rectangle(r.X + 8, r.Y + 26, 26, 24), Theme.Gold, Center);
            if (it.Read)
                TextRenderer.DrawText(g, "✓ مقروء", _numFont, new Rectangle(r.X + 8, r.Y + 8, 70, 18), Theme.Success, Center);
            else if (it.Minutes > 0)
                TextRenderer.DrawText(g, "⏱ " + ArabicText.Num(it.Minutes) + " د", _numFont, new Rectangle(r.X + 8, r.Y + 8, 70, 18), Theme.SubText, Center);
            // شريط الإكمال أسفل البطاقة
            if (it.Pct > 0.01 && !it.Read)
            {
                int pw = (int)((r.Width - 28) * Math.Min(1, it.Pct));
                using (var br = new SolidBrush(Theme.Border)) g.FillRectangle(br, r.X + 14, r.Bottom - 8, r.Width - 28, 3);
                using (var br = new SolidBrush(Theme.Accent)) g.FillRectangle(br, r.Right - 14 - pw, r.Bottom - 8, pw, 3);
            }
        }
    }

    static void DrawEmblem(Graphics g, int cx, int cy, Color bgColor, bool hot)
    {
        var gold = hot ? Theme.Gold : Color.FromArgb(200, Theme.Gold);
        using var gb = new SolidBrush(gold);
        using var bg = new SolidBrush(bgColor);
        g.FillEllipse(gb, cx - 11, cy - 11, 22, 22);
        g.FillEllipse(bg, cx - 6, cy - 12, 20, 20);
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / 5;
            float rad = i % 2 == 0 ? 5f : 2.2f;
            pts[i] = new PointF((float)(cx + 6 + rad * Math.Cos(a)), (float)(cy - 1 + rad * Math.Sin(a)));
        }
        g.FillPolygon(gb, pts);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _titleFont.Dispose(); _capFont.Dispose(); _subFont.Dispose(); _numFont.Dispose(); _hdrFont.Dispose(); }
        base.Dispose(disposing);
    }
}

