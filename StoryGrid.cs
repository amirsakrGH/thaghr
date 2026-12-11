using System.Drawing.Drawing2D;

namespace Thaghr;

public record IndexItem(int Ord, string Group, string Title, string Caption, string Subtitle, bool Read, bool Last, bool Fav = false, int Minutes = 0, double Pct = 0);

/// <summary>فهرس القصص (أنبياء/بطولات/سيرة): بطاقات متجاوبة مع عناوين مجموعات، تتغير الأعمدة حسب عرض النافذة فلا تتداخل</summary>
public class StoryGrid : ScrollCanvas
{
    // قيم بالبكسل عند ٩٦ DPI؛ تُضرب في مقياس الشاشة. ارتفاع البطاقة يُحسب من قياس النص الفعلي
    const int Pad = 24, Gap = 16, MinCardH = 176, MinCardW = 210, HeaderH = 46, TitleLines = 4, SubLines = 6;

    List<IndexItem> _items = new();

    List<(string Name, Rectangle Bounds)> _accCache;   // يُفرَّغ مع كل تخطيط
    protected override IReadOnlyList<(string Name, Rectangle Bounds)> AccItems() => _accCache ??=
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
    /// <summary>البطاقة ومساحات نصوصها (كل بطاقات الصف بنفس المساحات فتتحاذى النصوص)</summary>
    readonly List<(Rectangle R, int Index, int Top, int TitleH, int CapH, int SubH, bool Cut)> _cards = new();
    readonly ToolTip _tip = new();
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
    // TextBoxControl: لا يُرسم سطر مقطوع نصفه، و«…» في آخر سطر ظاهر
    const TextFormatFlags Wrap = Center | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.EndEllipsis;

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

    int TextH(string text, Font f, int width) => string.IsNullOrEmpty(text) ? 0 :
        TextRenderer.MeasureText(text, f, new Size(width, int.MaxValue), Wrap & ~TextFormatFlags.EndEllipsis).Height;

    /// <summary>أعلى البطاقة: الرقم والشارة والنجمة والزخرفة، والعنوان يبدأ تحتها</summary>
    int TopArea => Math.Max(S(50), S(8) + _numFont.Height + _hdrFont.Height + S(2));

    protected override void Relayout()
    {
        _cards.Clear();
        _headers.Clear();
        _accCache = null;
        var vp = Viewport;
        int pad = S(Pad), gap = S(Gap);
        int usable = Math.Max(S(MinCardW), vp.Width - 2 * pad);
        int cols = Math.Max(1, (usable + gap) / (S(MinCardW) + gap));
        int cardW = (usable - (cols - 1) * gap) / cols, textW = cardW - S(20);
        int titleLine = TextH("ا", _titleFont, textW), subLine = TextH("ا", _subFont, textW);
        int top = TopArea, bottom = S(18);
        int y = pad;
        string group = null;
        var row = new List<int>();
        void Flush()
        {
            if (row.Count == 0) return;
            int titleH = 0, subH = 0, capH = 0;
            bool[] cut = new bool[row.Count];
            for (int j = 0; j < row.Count; j++)
            {
                var it = _items[row[j]];
                int th = TextH(it.Title, _titleFont, textW), sh = TextH(it.Subtitle, _subFont, textW);
                cut[j] = th > TitleLines * titleLine || sh > SubLines * subLine;
                titleH = Math.Max(titleH, Math.Min(th, TitleLines * titleLine));
                subH = Math.Max(subH, Math.Min(sh, SubLines * subLine));
                if (!string.IsNullOrEmpty(it.Caption)) capH = _capFont.Height + S(2);
            }
            int h = Math.Max(S(MinCardH), top + titleH + capH + S(8) + subH + bottom);
            for (int j = 0; j < row.Count; j++)
            {
                int x = vp.X + pad + (cols - 1 - j) * (cardW + gap);   // أول بطاقة في أقصى اليمين (RTL)
                _cards.Add((new Rectangle(x, y, cardW, h), row[j], top, titleH, capH, subH, cut[j]));
            }
            y += h + gap;
            row.Clear();
        }
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            if (it.Group != group && !string.IsNullOrEmpty(it.Group))
            {
                Flush();
                int hh = Math.Max(S(HeaderH), _hdrFont.Height + S(16));
                _headers.Add((new Rectangle(vp.X + pad, y, usable, hh), it.Group));
                y += hh + S(8);
                group = it.Group;
            }
            row.Add(i);
            if (row.Count == cols) Flush();
        }
        Flush();
        ContentHeight = _items.Count == 0 ? 0 : y + pad - gap;
    }

#if DEBUG
    /// <summary>لأداة --snap: أي نص يخرج عن بطاقته أو يتداخل مع غيره، وأي عنوان اختُصر بـ «…»</summary>
    internal IEnumerable<string> LayoutProblems()
    {
        foreach (var c in _cards)
        {
            var it = _items[c.Index];
            int titleTop = c.R.Y + c.Top, capTop = titleTop + c.TitleH, subTop = c.R.Bottom - S(18) - c.SubH;
            if (capTop + c.CapH > subTop) yield return $"overlap «{it.Title}»: caption/subtitle";
            if (subTop + c.SubH > c.R.Bottom - S(8)) yield return $"overflow «{it.Title}»: subtitle past card bottom";
            if (titleTop < c.R.Y + S(8) + _numFont.Height) yield return $"overlap «{it.Title}»: title under badges";
            if (c.R.X < Viewport.X || c.R.Right > Viewport.Right) yield return $"outside «{it.Title}»: card wider than view";
            if (c.Cut) yield return $"ellipsis «{it.Title}» (full text in tooltip)";
        }
    }
#endif

    int HitTest(Point p)
    {
        var pt = new Point(p.X, p.Y + ScrollY);
        foreach (var c in _cards) if (c.R.Contains(pt)) return c.Index;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h != _hover)
        {
            _hover = h;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            var c = _cards.FirstOrDefault(x => x.Index == h);
            _tip.SetToolTip(this, h >= 0 && c.Cut ? _items[h].Title + "\n" + _items[h].Subtitle : null);   // النص الكامل لما اختُصر
            Invalidate();
        }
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

        foreach (var c in _cards)
        {
            var r = new Rectangle(c.R.X, c.R.Y - ScrollY, c.R.Width, c.R.Height);
            if (r.Bottom < 0 || r.Y > Height) continue;
            var it = _items[c.Index];
            bool hot = c.Index == _hover;

            using (var path = Theme.RoundRect(r, S(14)))
            {
                using (var br = new SolidBrush(hot ? Theme.CardHover : Theme.Card)) g.FillPath(br, path);
                using var pen = new Pen(it.Last || hot ? Theme.Accent : Theme.Border, hot || it.Last ? 2f : 1.2f);
                g.DrawPath(pen, path);
            }

            DrawEmblem(g, r.X + r.Width / 2, r.Y + S(28), hot ? Theme.CardHover : Theme.Card, hot, K);

            int tx = r.X + S(10), tw = r.Width - S(20), y = r.Y + c.Top;
            TextRenderer.DrawText(g, it.Title, _titleFont, new Rectangle(tx, y, tw, c.TitleH), Theme.Text, Wrap);
            if (!string.IsNullOrEmpty(it.Caption))
                TextRenderer.DrawText(g, it.Caption, _capFont, new Rectangle(tx, y + c.TitleH, tw, c.CapH), Theme.SubText, Center | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (!string.IsNullOrEmpty(it.Subtitle))
                TextRenderer.DrawText(g, it.Subtitle, _subFont, new Rectangle(tx, r.Bottom - S(18) - c.SubH, tw, c.SubH), Theme.Gold, Wrap);

            int badgeH = _numFont.Height;
            string num = it.Ord < 100 ? ArabicText.Num(it.Ord) : "";
            int numW = TextRenderer.MeasureText(num, _numFont).Width + S(8);
            TextRenderer.DrawText(g, num, _numFont, new Rectangle(r.Right - S(8) - numW, r.Y + S(8), numW, badgeH), Theme.SubText, Center);
            string badge = it.Read ? "✓ مقروء" : it.Minutes > 0 ? "⏱ " + ArabicText.Num(it.Minutes) + " د" : null;
            if (badge != null)
            {
                int bw = TextRenderer.MeasureText(badge, _numFont).Width + S(8);
                TextRenderer.DrawText(g, badge, _numFont, new Rectangle(r.X + S(8), r.Y + S(8), bw, badgeH), it.Read ? Theme.Success : Theme.SubText, Center);
            }
            if (it.Fav)
                TextRenderer.DrawText(g, "★", _hdrFont, new Rectangle(r.X + S(8), r.Y + S(8) + badgeH, _hdrFont.Height, _hdrFont.Height), Theme.Gold, Center);
            // شريط الإكمال أسفل البطاقة
            if (it.Pct > 0.01 && !it.Read)
            {
                int pw = (int)((r.Width - S(28)) * Math.Min(1, it.Pct));
                using (var br = new SolidBrush(Theme.Border)) g.FillRectangle(br, r.X + S(14), r.Bottom - S(8), r.Width - S(28), S(3));
                using (var br = new SolidBrush(Theme.Accent)) g.FillRectangle(br, r.Right - S(14) - pw, r.Bottom - S(8), pw, S(3));
            }
        }
    }

    static void DrawEmblem(Graphics g, int cx, int cy, Color bgColor, bool hot, float k)
    {
        var gold = hot ? Theme.Gold : Color.FromArgb(200, Theme.Gold);
        using var gb = new SolidBrush(gold);
        using var bg = new SolidBrush(bgColor);
        g.FillEllipse(gb, cx - 11 * k, cy - 11 * k, 22 * k, 22 * k);
        g.FillEllipse(bg, cx - 6 * k, cy - 12 * k, 20 * k, 20 * k);
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / 5;
            float rad = (i % 2 == 0 ? 5f : 2.2f) * k;
            pts[i] = new PointF((float)(cx + 6 * k + rad * Math.Cos(a)), (float)(cy - k + rad * Math.Sin(a)));
        }
        g.FillPolygon(gb, pts);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _tip.Dispose(); _titleFont.Dispose(); _capFont.Dispose(); _subFont.Dispose(); _numFont.Dispose(); _hdrFont.Dispose(); }
        base.Dispose(disposing);
    }
}

