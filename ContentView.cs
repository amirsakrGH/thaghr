namespace Thaghr;

/// <summary>عرض البطاقات (الأذكار والأدعية والمفضلة ونتائج البحث): مرسوم يدوياً، بعرض أقصى مريح للقراءة.
/// نقرة مزدوجة = نسخ؛ زر الفأرة الأيمن = نسخ / مفضلة.</summary>
public class ContentView : ScrollCanvas
{
    class Card { public Item Item; public string Title, Body, Source; public bool Quran; public int Y, H, TitleH, BodyH, SrcH; }

    readonly List<Card> _cards = new();
    Font _titleFont, _bodyFont, _quranFont, _srcFont;
    HashSet<int> _favs = new();
    const int Pad = 22, Gap = 14, Inner = 18, MaxW = 860;

    const TextFormatFlags Flags = TextFormatFlags.Right | TextFormatFlags.RightToLeft |
                                  TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    public event Action Copied;
    /// <summary>طلب تبديل المفضلة لعنصر (id موجب = ذكر/دعاء)</summary>
    public event Action<Item> FavToggled;
    /// <summary>نقرة على بطاقة قصة (Id سالب = رقم القصة) أو علامة فقرة (Category = "bookmark")</summary>
    public event Action<Item> Opened;
    public event Action<Item> BookmarkRemove;
    public const string BookmarkCategory = "bookmark";

    static bool Openable(Item it) => it.Id < 0 || it.Category == BookmarkCategory;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string EmptyText { get; set; } = "لا توجد نتائج";

    public ContentView() { BuildFonts(); AccessibleName = "قائمة الأذكار"; }

    void BuildFonts()
    {
        _titleFont?.Dispose(); _bodyFont?.Dispose(); _quranFont?.Dispose(); _srcFont?.Dispose();
        _titleFont = Theme.Font(12f, FontStyle.Bold);
        _bodyFont = Theme.ReadingFont(15f * (float)Settings.ReaderScale);   // نص الذكر ٢٠ بكسل × مقياس القراءة
        _quranFont = Theme.QuranFont(15f * (float)Settings.ReaderScale);  // سور وآيات بعلامات المصحف (۝) التي لا يحويها Cairo
        _srcFont = Theme.Font(10f);
    }

    public void SetItems(IEnumerable<Item> items, HashSet<int> favs = null, bool keepScroll = false)
    {
        _favs = favs ?? new HashSet<int>();
        _cards.Clear();
        foreach (var it in items)
            _cards.Add(new Card { Item = it, Quran = it.Body.IndexOfAny(new[] { '۝', 'ۖ', 'ۚ', 'ۗ' }) >= 0, Title = ArabicText.Display(it.Title), Body = ArabicText.Display(it.Body), Source = ArabicText.Display(it.Source ?? "") });
        BuildFonts();
        int y = ScrollY;
        ResetScroll();
        Relayout();
        if (keepScroll) ScrollTo(y);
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
            c.TitleH = TextRenderer.MeasureText(c.Title, _titleFont, new Size(textW - 30, 5000), Flags).Height;
            c.BodyH = TextRenderer.MeasureText(c.Body, c.Quran ? _quranFont : _bodyFont, new Size(textW, 5000), Flags).Height;
            c.SrcH = string.IsNullOrEmpty(c.Source) ? 0 : TextRenderer.MeasureText(c.Source, _srcFont, new Size(textW, 5000), Flags).Height;
            c.H = Inner + c.TitleH + 10 + c.BodyH + (c.SrcH > 0 ? 14 + c.SrcH : 0) + Inner;
            c.Y = y;
            y += c.H + Gap;
        }
        ContentHeight = _cards.Count == 0 ? 0 : y + Pad - Gap;
    }

    Card At(Point p)
    {
        int y = p.Y + ScrollY;
        return _cards.FirstOrDefault(k => y >= k.Y && y <= k.Y + k.H);
    }

    protected override IReadOnlyList<(string Name, Rectangle Bounds)> AccItems() =>
        _cards.Select(c => (c.Title + ". " + c.Body + (c.Source.Length > 0 ? ". " + c.Source : "") + (_favs.Contains(c.Item.Id) ? ". في المفضلة" : ""),
                            new Rectangle(CardX, c.Y, CardW, c.H))).ToList();

    /// <summary>Enter: يفتح القصة أو العلامة، وإلا ينسخ الذكر</summary>
    protected override void AccActivate(int index)
    {
        if (index >= _cards.Count) return;
        var c = _cards[index];
        if (Openable(c.Item)) Opened?.Invoke(c.Item); else Copy(c);
    }

    void Copy(Card c)
    {
        try
        {
            // النسخ دائماً بالنص الأصلي المشكول
            Clipboard.SetText(c.Item.Title + "\n\n" + c.Item.Body + (string.IsNullOrEmpty(c.Item.Source) ? "" : "\n\n(" + c.Item.Source + ")"));
            Copied?.Invoke();
        }
        catch { /* الحافظة مشغولة */ }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var c = At(e.Location);
        if (c != null) Copy(c);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var c = At(e.Location);
        Cursor = c != null && Openable(c.Item) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var c = At(e.Location);
        if (c == null) return;
        if (e.Button == MouseButtons.Left && Openable(c.Item)) { Opened?.Invoke(c.Item); return; }
        if (e.Button != MouseButtons.Right) return;
        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = Theme.Font(10.5f), Renderer = new ThemedMenuRenderer(), BackColor = Theme.Card };
        menu.Items.Add(new ToolStripMenuItem("نسخ النص", null, (_, _) => Copy(c)) { ForeColor = Theme.Text });
        if (c.Item.Category == BookmarkCategory)
            menu.Items.Add(new ToolStripMenuItem("حذف العلامة", null, (_, _) => BookmarkRemove?.Invoke(c.Item)) { ForeColor = Theme.Text });
        if (c.Item.Id > 0 && c.Item.Category != BookmarkCategory && Settings.FavoritesEnabled)
            menu.Items.Add(new ToolStripMenuItem(_favs.Contains(c.Item.Id) ? "إزالة من المفضلة" : "إضافة إلى المفضلة ★", null, (_, _) => FavToggled?.Invoke(c.Item)) { ForeColor = Theme.Text });
        menu.Closed += (_, _) => BeginInvoke(new Action(() => { var f = menu.Font; menu.Dispose(); f.Dispose(); }));   // الخط أُنشئ لهذه القائمة وحدها
        menu.Show(this, e.Location);
    }

    protected override void DrawContent(Graphics g)
    {
        if (_cards.Count == 0)
        {
            TextRenderer.DrawText(g, EmptyText, _titleFont, ClientRectangle, Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.WordBreak);
            return;
        }

        int w = CardW, x0 = CardX, textW = w - 2 * Inner - 8;
        using var cardBrush = new SolidBrush(Theme.Card);
        using var goldBrush = new SolidBrush(Theme.Gold);
        using var border = new Pen(Theme.Border);

        foreach (var c in _cards)
        {
            int top = c.Y - ScrollY;
            if (top + c.H < 0 || top > Height) continue;
            var rect = new Rectangle(x0, top, w, c.H);
            using (var path = Theme.RoundRect(rect, 12)) { g.FillPath(cardBrush, path); g.DrawPath(border, path); }
            g.FillRectangle(goldBrush, rect.Right - 5, rect.Y + 14, 3, c.H - 28);

            int x = rect.X + Inner, y = rect.Y + Inner;
            if (_favs.Contains(c.Item.Id))
                TextRenderer.DrawText(g, "★", _titleFont, new Rectangle(x, y, 24, c.TitleH), Theme.Gold, TextFormatFlags.Left | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, c.Title, _titleFont, new Rectangle(x + 30, y, textW - 30, c.TitleH), Theme.Gold, Flags);
            y += c.TitleH + 10;
            TextRenderer.DrawText(g, c.Body, c.Quran ? _quranFont : _bodyFont, new Rectangle(x, y, textW, c.BodyH), Theme.Text, Flags);
            y += c.BodyH + 14;
            if (c.SrcH > 0)
                TextRenderer.DrawText(g, c.Source, _srcFont, new Rectangle(x, y, textW, c.SrcH), Theme.SubText, Flags);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _titleFont.Dispose(); _bodyFont.Dispose(); _quranFont.Dispose(); _srcFont.Dispose(); }
        base.Dispose(disposing);
    }
}
