using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;

namespace GundiBatout;

/// <summary>
/// وضع قراءة القصة: عمود نصي بعرض أقصى ٨٠٠ بكسل في المنتصف، عناوين فرعية، فقرات بتباعد مريح،
/// وصناديق اقتباس مميزة للآيات (﴿ ﴾) والأحاديث (« »)، وشريط تنقل (السابق / الفهرس / التالي) في آخر القصة.
/// صيغة النص: سطر يبدأ بـ "## " عنوان فرعي، وسطر فارغ يفصل الفقرات؛ والآيات والأحاديث تُستخرج تلقائياً من النص.
/// </summary>
public class StoryReader : ScrollCanvas
{
    enum Kind { Heading, Para, Verse, Hadith }
    class Block { public Kind Kind; public string Text; public int Y, H; }

    readonly List<Block> _blocks = new();
    StoryRow _story;
    string _prevTitle, _nextTitle;
    int _titleH, _subH, _srcY, _srcH, _navY;
    Rectangle _prevBtn, _indexBtn, _nextBtn;
    bool _endFired;
    int _hoverBtn = -1;

    const int MaxW = 800, Pad = 28, Para = 16, NavH = 70;

    Font _titleFont, _subFont, _headFont, _bodyFont, _quoteFont, _srcFont, _navFont, _navSmall, _toolFont;
    double _scale = 1.0;
    const int Strip = 46;   // شريط الأدوات الثابت أعلى القراءة

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool ShowFav { get; set; } = true;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool ShowFontButtons { get; set; } = true;
    bool _isFav;
    Rectangle _favBtn, _plusBtn, _minusBtn;
    int _hoverTool = -1;

    public StoryReader() { BuildFonts(); }

    void BuildFonts()
    {
        DisposeFonts();
        float k = (float)_scale;
        _titleFont = Theme.Font(24f * k, FontStyle.Bold);
        _subFont = Theme.Font(12f * k);
        _headFont = Theme.Font(16.5f * k, FontStyle.Bold);
        _bodyFont = Theme.Font(14.5f * k);
        _quoteFont = Theme.Font(15f * k);
        _srcFont = Theme.Font(10f * k);
        _navFont = Theme.Font(11f, FontStyle.Bold);
        _navSmall = Theme.Font(9f);
        _toolFont = Theme.Font(10.5f, FontStyle.Bold);
    }

    void DisposeFonts()
    {
        foreach (var f in new[] { _titleFont, _subFont, _headFont, _bodyFont, _quoteFont, _srcFont, _navFont, _navSmall, _toolFont })
            f?.Dispose();
    }

    /// <summary>تطبيق مقياس الخط (٠٫٨–١٫٨) وإعادة التخطيط مع الحفاظ على بداية القصة</summary>
    public void ApplyScale(double scale)
    {
        scale = Math.Clamp(scale, 0.8, 1.8);
        if (Math.Abs(scale - _scale) < 0.001) return;
        _scale = scale;
        BuildFonts();
        Relayout();
        Invalidate();
    }

    public double FontScale => _scale;

    public event Action Prev, Next, Index, ReachedEnd, FavToggled;
    public event Action<double> ScaleChanged;

    const TextFormatFlags Flags = TextFormatFlags.Right | TextFormatFlags.RightToLeft |
                                  TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
    const TextFormatFlags CenterFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                        TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                                        TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;

    static readonly Regex QuoteRx = new(@"(﴿[^﴾]{12,}﴾(?:\s*\([^)]{2,40}\))?|«[^»]{20,}»)", RegexOptions.Compiled);

    public void SetStory(StoryRow story, string prevTitle, string nextTitle, bool isFav = false)
    {
        _isFav = isFav;
        _story = story;
        _prevTitle = prevTitle;
        _nextTitle = nextTitle;
        _endFired = false;
        _blocks.Clear();
        Parse(story.Body);
        ResetScroll();
        Relayout();
        Invalidate();
        CheckEnd();
    }

    void Parse(string body)
    {
        var para = new List<string>();
        void FlushPara()
        {
            if (para.Count == 0) return;
            AddParagraph(string.Join(" ", para));
            para.Clear();
        }
        foreach (var raw in body.Split('\n'))
        {
            string line = raw.Trim();
            if (line.StartsWith("## ")) { FlushPara(); _blocks.Add(new Block { Kind = Kind.Heading, Text = line[3..].Trim() }); }
            else if (line.Length == 0) FlushPara();
            else para.Add(line);
        }
        FlushPara();
    }

    void AddParagraph(string text)
    {
        foreach (var piece in QuoteRx.Split(text))
        {
            string t = piece.Trim().TrimStart('،', ',', '.', '؛', ' ');
            if (t.Length == 0 || t.All(ch => char.IsPunctuation(ch) || char.IsWhiteSpace(ch))) continue;
            if (t.StartsWith("﴿")) _blocks.Add(new Block { Kind = Kind.Verse, Text = t });
            else if (t.StartsWith("«") && t.EndsWith("»")) _blocks.Add(new Block { Kind = Kind.Hadith, Text = t });
            else _blocks.Add(new Block { Kind = Kind.Para, Text = t });
        }
    }

    int ColW => Math.Min(MaxW, Viewport.Width - 2 * Pad);
    int ColX => Viewport.X + (Viewport.Width - ColW) / 2;

    protected override void Relayout()
    {
        if (_story == null) return;
        int w = ColW;
        int y = 32 + Strip;
        _titleH = TextRenderer.MeasureText(_story.Title, _titleFont, new Size(w, 2000), Flags).Height;
        y += _titleH + 6;
        string sub = SubLine();
        _subH = sub.Length == 0 ? 0 : TextRenderer.MeasureText(sub, _subFont, new Size(w, 2000), Flags).Height;
        y += _subH + (_subH > 0 ? 8 : 0) + 22;

        foreach (var b in _blocks)
        {
            int tw = b.Kind is Kind.Verse or Kind.Hadith ? w - 56 : w;
            var f = b.Kind switch { Kind.Heading => _headFont, Kind.Para => _bodyFont, _ => _quoteFont };
            int h = TextRenderer.MeasureText(b.Text, f, new Size(tw, 20000), Flags).Height;
            if (b.Kind == Kind.Heading) y += 12;
            b.Y = y;
            b.H = b.Kind is Kind.Verse or Kind.Hadith ? h + 32 : h;
            y += b.H + (b.Kind == Kind.Heading ? 10 : Para);
        }

        y += 10;
        _srcY = y;
        string src = SrcLine();
        _srcH = src.Length == 0 ? 0 : TextRenderer.MeasureText(src, _srcFont, new Size(w - 36, 2000), Flags).Height + 30;
        y += _srcH + 28;

        _navY = y;
        int gap = 12, bw = (w - 2 * gap) / 3, x0 = ColX;
        // السابق في اليمين (RTL)، التالي في اليسار
        _prevBtn = new Rectangle(x0 + w - bw, y, bw, NavH);
        _indexBtn = new Rectangle(x0 + bw + gap, y, bw, NavH);
        _nextBtn = new Rectangle(x0, y, bw, NavH);
        ContentHeight = y + NavH + 48;
        LayoutTools();
    }

    void LayoutTools()
    {
        int right = ColX + ColW, y = 6, h = Strip - 12, gap = 8;
        _favBtn = _plusBtn = _minusBtn = Rectangle.Empty;
        if (ShowFav) { _favBtn = new Rectangle(right - 130, y, 130, h); right -= 130 + gap; }
        if (ShowFontButtons)
        {
            _plusBtn = new Rectangle(right - 46, y, 46, h); right -= 46 + gap;
            _minusBtn = new Rectangle(right - 46, y, 46, h);
        }
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutTools(); }

    public void RefreshTools(bool showFav, bool showFont)
    {
        ShowFav = showFav;
        ShowFontButtons = showFont;
        LayoutTools();
        Invalidate();
    }

    int ToolAt(Point p)
    {
        if (p.Y > Strip) return -1;
        if (_favBtn.Contains(p)) return 0;
        if (_plusBtn.Contains(p)) return 1;
        if (_minusBtn.Contains(p)) return 2;
        return -1;
    }

    void DrawTools(Graphics g)
    {
        // شريط ثابت يغطي ما يمر تحته من النص
        using (var br = new SolidBrush(Theme.Bg)) g.FillRectangle(br, 0, 0, Width, Strip);
        using (var pen = new Pen(Color.FromArgb(40, Theme.Gold))) g.DrawLine(pen, 0, Strip - 1, Width, Strip - 1);
        void Btn(Rectangle r, string text, bool hot, bool gold)
        {
            if (r.IsEmpty) return;
            using var path = Theme.RoundRect(r, 10);
            using (var br = new SolidBrush(gold ? Theme.Gold : hot ? Theme.CardHover : Theme.Card)) g.FillPath(br, path);
            TextRenderer.DrawText(g, text, _toolFont, r, gold ? Theme.OnGold : Theme.Text, CenterFlags);
        }
        Btn(_favBtn, _isFav ? "★ في المفضلة" : "☆ أضف للمفضلة", _hoverTool == 0, _isFav);
        Btn(_plusBtn, "أ +", _hoverTool == 1, false);
        Btn(_minusBtn, "أ −", _hoverTool == 2, false);
        if (!_minusBtn.IsEmpty)
            TextRenderer.DrawText(g, ((int)Math.Round(_scale * 100)) + "%", _navSmall,
                new Rectangle(_minusBtn.X - 52, _minusBtn.Y, 48, _minusBtn.Height), Theme.SubText, CenterFlags);
    }

    string SubLine() => string.IsNullOrWhiteSpace(_story?.Subtitle) ? "" : _story.Subtitle;
    string SrcLine() => string.IsNullOrWhiteSpace(_story?.Source) ? "" : "المراجع والتوثيق: " + _story.Source.Trim().Trim('[', ']').Replace("المصدر: ", "");

    protected override void OnScrolled() { CheckEnd(); }

    void CheckEnd()
    {
        if (_endFired || _story == null) return;
        if (ScrollY + Height >= ContentHeight - 160)
        {
            _endFired = true;
            ReachedEnd?.Invoke();
        }
    }

    Rectangle[] Btns => new[] { _prevBtn, _indexBtn, _nextBtn };

    void ChangeScale(double delta)
    {
        double before = ScrollY > 0 && ContentHeight > 0 ? (double)ScrollY / ContentHeight : 0;
        ApplyScale(_scale + delta);
        ScrollTo((int)(before * ContentHeight));
        ScaleChanged?.Invoke(_scale);
    }

    bool BtnEnabled(int i) => i == 1 || (i == 0 ? _prevTitle != null : _nextTitle != null);

    int BtnAt(Point p)
    {
        var pt = new Point(p.X, p.Y + ScrollY);
        var b = Btns;
        for (int i = 0; i < 3; i++) if (b[i].Contains(pt) && BtnEnabled(i)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int t = ToolAt(e.Location);
        if (t != _hoverTool) { _hoverTool = t; Invalidate(); }
        if (t >= 0) { Cursor = Cursors.Hand; return; }
        int h = BtnAt(e.Location);
        if (h != _hoverBtn) { _hoverBtn = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        switch (ToolAt(e.Location))
        {
            case 0: _isFav = !_isFav; FavToggled?.Invoke(); Invalidate(); return;
            case 1: ChangeScale(+0.1); return;
            case 2: ChangeScale(-0.1); return;
        }
        if (e.Y <= Strip) return;
        switch (BtnAt(e.Location))
        {
            case 0: Prev?.Invoke(); break;
            case 1: Index?.Invoke(); break;
            case 2: Next?.Invoke(); break;
        }
    }

    protected override void DrawContent(Graphics g)
    {
        if (_story == null) return;
        int w = ColW, x = ColX, sy = ScrollY;

        int y = 32 + Strip - sy;
        TextRenderer.DrawText(g, _story.Title, _titleFont, new Rectangle(x, y, w, _titleH), Theme.Gold, Flags);
        y += _titleH + 6;
        string sub = SubLine();
        if (sub.Length > 0)
        {
            TextRenderer.DrawText(g, sub, _subFont, new Rectangle(x, y, w, _subH), Theme.SubText, Flags);
            y += _subH + 8;
        }
        using (var pen = new Pen(Color.FromArgb(120, Theme.Gold), 1.5f))
            g.DrawLine(pen, x + w - 90, y + 8, x + w, y + 8);

        foreach (var b in _blocks)
        {
            int by = b.Y - sy;
            if (by + b.H < 0 || by > Height) continue;
            switch (b.Kind)
            {
                case Kind.Heading:
                    TextRenderer.DrawText(g, b.Text, _headFont, new Rectangle(x, by, w, b.H), Theme.Gold, Flags);
                    break;
                case Kind.Para:
                    TextRenderer.DrawText(g, b.Text, _bodyFont, new Rectangle(x, by, w, b.H), Theme.Text, Flags);
                    break;
                default:
                    DrawQuote(g, b, new Rectangle(x, by, w, b.H));
                    break;
            }
        }

        if (_srcH > 0)
        {
            var r = new Rectangle(x, _srcY - sy, w, _srcH);
            using (var path = Theme.RoundRect(r, 10))
            using (var br = new SolidBrush(Theme.Sidebar)) g.FillPath(br, path);
            TextRenderer.DrawText(g, SrcLine(), _srcFont, new Rectangle(r.X + 18, r.Y + 15, r.Width - 36, r.Height - 30), Theme.SubText, Flags);
        }

        string[] labels = { "السابق", "فهرس القصص", "التالي" };
        string[] subs = { _prevTitle, _story.Section == Database.Prophets ? "العودة للفهرس" : "العودة للفهرس", _nextTitle };
        var btns = Btns;
        for (int i = 0; i < 3; i++)
        {
            var r = new Rectangle(btns[i].X, btns[i].Y - sy, btns[i].Width, btns[i].Height);
            if (r.Bottom < 0 || r.Y > Height) continue;
            bool on = BtnEnabled(i), hot = i == _hoverBtn;
            using (var path = Theme.RoundRect(r, 12))
            {
                using var br = new SolidBrush(i == 1 ? (hot ? Theme.Gold : Color.FromArgb(200, Theme.Gold)) : hot ? Theme.CardHover : Theme.Card);
                g.FillPath(br, path);
                if (i != 1) { using var pen = new Pen(Color.FromArgb(on ? 120 : 40, Theme.Gold), 1.2f); g.DrawPath(pen, path); }
            }
            var fg = i == 1 ? Theme.OnGold : on ? Theme.Text : Color.FromArgb(90, Theme.SubText);
            string arrow = i == 0 ? "→ " : i == 2 ? " ←" : "";
            TextRenderer.DrawText(g, i == 0 ? arrow + labels[i] : i == 2 ? labels[i] + arrow : labels[i], _navFont,
                i == 1 ? new Rectangle(r.X + 6, r.Y, r.Width - 12, r.Height) : new Rectangle(r.X + 6, r.Y + 8, r.Width - 12, 26), fg, CenterFlags);
            string s2 = i == 1 ? "" : subs[i] ?? "";
            if (s2.Length > 0)
                TextRenderer.DrawText(g, s2, _navSmall, new Rectangle(r.X + 8, r.Y + 36, r.Width - 16, 24), on ? Theme.SubText : Color.FromArgb(90, Theme.SubText), CenterFlags);
        }
        DrawTools(g);
    }

    void DrawQuote(Graphics g, Block b, Rectangle r)
    {
        bool verse = b.Kind == Kind.Verse;
        using (var path = Theme.RoundRect(r, 12))
        {
            using var br = new SolidBrush(verse ? Theme.VerseBg : Theme.Sidebar);
            g.FillPath(br, path);
        }
        using (var gold = new SolidBrush(verse ? Theme.Gold : Theme.Success))
            g.FillRectangle(gold, r.Right - 6, r.Y + 12, 4, r.Height - 24);
        TextRenderer.DrawText(g, b.Text, _quoteFont, new Rectangle(r.X + 24, r.Y + 16, r.Width - 56, r.Height - 32),
            verse ? Theme.VerseText : Theme.Text, Flags);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) DisposeFonts();
        base.Dispose(disposing);
    }
}
