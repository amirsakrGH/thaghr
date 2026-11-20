namespace GundiBatout;

/// <summary>عرض البطاقات (الأذكار والأدعية ونتائج البحث): مرسوم يدوياً، بعرض أقصى مريح للقراءة</summary>
public class ContentView : ScrollCanvas
{
    class Card { public Item Item; public int Y, H, TitleH, BodyH, SrcH; }

    readonly List<Card> _cards = new();
    readonly Font _titleFont = Theme.Font(14.5f, FontStyle.Bold);
    readonly Font _bodyFont = Theme.Font(13f);
    readonly Font _srcFont = Theme.Font(9.5f);
    const int Pad = 22, Gap = 14, Inner = 18, MaxW = 860;

    const TextFormatFlags Flags = TextFormatFlags.Right | TextFormatFlags.RightToLeft |
                                  TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    public event Action Copied;

    public void SetItems(IEnumerable<Item> items)
    {
        _cards.Clear();
        foreach (var it in items) _cards.Add(new Card { Item = it });
        ResetScroll();
        Relayout();
        Invalidate();
    }

    int CardW => Math.Max(260, Math.Min(MaxW, Viewport.Width - 2 * Pad));
    int CardX => Viewport.X + (Viewport.Width - CardW) / 2;

    protected override void Relayout()
    {
        int textW = CardW - 2 * Inner - 8;
        int y = Pad;
        foreach (var c in _cards)
        {
            c.TitleH = TextRenderer.MeasureText(c.Item.Title, _titleFont, new Size(textW, 5000), Flags).Height;
            c.BodyH = TextRenderer.MeasureText(c.Item.Body, _bodyFont, new Size(textW, 5000), Flags).Height;
            c.SrcH = string.IsNullOrEmpty(c.Item.Source) ? 0
                   : TextRenderer.MeasureText(c.Item.Source, _srcFont, new Size(textW, 5000), Flags).Height;
            c.H = Inner + c.TitleH + 10 + c.BodyH + (c.SrcH > 0 ? 14 + c.SrcH : 0) + Inner;
            c.Y = y;
            y += c.H + Gap;
        }
        ContentHeight = _cards.Count == 0 ? 0 : y + Pad - Gap;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        int y = e.Y + ScrollY;
        var c = _cards.FirstOrDefault(k => y >= k.Y && y <= k.Y + k.H);
        if (c == null) return;
        try
        {
            Clipboard.SetText(c.Item.Title + "\n\n" + c.Item.Body + (string.IsNullOrEmpty(c.Item.Source) ? "" : "\n\n(" + c.Item.Source + ")"));
            Copied?.Invoke();
        }
        catch { /* الحافظة مشغولة */ }
    }

    protected override void DrawContent(Graphics g)
    {
        if (_cards.Count == 0)
        {
            TextRenderer.DrawText(g, "لا توجد نتائج", _bodyFont, ClientRectangle, Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);
            return;
        }

        int w = CardW, x0 = CardX, textW = w - 2 * Inner - 8;
        using var cardBrush = new SolidBrush(Theme.Card);
        using var goldBrush = new SolidBrush(Theme.Gold);

        foreach (var c in _cards)
        {
            int top = c.Y - ScrollY;
            if (top + c.H < 0 || top > Height) continue;
            var rect = new Rectangle(x0, top, w, c.H);
            using (var path = Theme.RoundRect(rect, 12)) g.FillPath(cardBrush, path);
            g.FillRectangle(goldBrush, rect.Right - 5, rect.Y + 14, 3, c.H - 28);

            int x = rect.X + Inner, y = rect.Y + Inner;
            TextRenderer.DrawText(g, c.Item.Title, _titleFont, new Rectangle(x, y, textW, c.TitleH), Theme.Gold, Flags);
            y += c.TitleH + 10;
            TextRenderer.DrawText(g, c.Item.Body, _bodyFont, new Rectangle(x, y, textW, c.BodyH), Theme.Text, Flags);
            y += c.BodyH + 14;
            if (c.SrcH > 0)
                TextRenderer.DrawText(g, c.Item.Source, _srcFont, new Rectangle(x, y, textW, c.SrcH), Theme.SubText, Flags);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _titleFont.Dispose(); _bodyFont.Dispose(); _srcFont.Dispose(); }
        base.Dispose(disposing);
    }
}
