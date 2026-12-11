using System.Text.RegularExpressions;

namespace Thaghr;

/// <summary>
/// صفحة القراءة الطويلة (قصص الأنبياء، السيرة، البطولات). صيغة النص:
///   "## عنوان"   فصل (يظهر في فهرس الفصول مع وقت قراءته)
///   "### عنوان"  عنوان فرعي داخل الفصل
///   "المصادر: …" أو "مصادر الفصل: …"  صندوق مصادر صغير
///   سطر فارغ يفصل الفقرات، والآيات ﴿…﴾ والأحاديث «…» تُستخرج تلقائياً في صناديق اقتباس.
/// السطور تُلفّ يدوياً حتى يمكن التحكم في تباعد الأسطر، ويُرسم الظاهر فقط (لا مشكلة مع آلاف الكلمات).
/// </summary>
public class StoryReader : ScrollCanvas
{
    enum Kind { Chapter, Sub, Para, Verse, Hadith, Sources }
    class Block { public Kind Kind; public string Raw, Text; public int Y, H; public List<string> Lines = new(); public int LineH; public int Minutes; }

    readonly List<Block> _blocks = new();
    StoryRow _story;
    string _body = "";
    string _prevTitle, _nextTitle;
    int _titleH, _subH, _srcY, _srcH, _navY, _totalMinutes;
    Rectangle _prevBtn, _indexBtn, _nextBtn;
    bool _endFired;
    int _hoverBtn = -1;

    // بكسلات عند ٩٦ DPI ومقياس واجهة ١٠٠٪؛ تُضرب في S() لأن الخطوط تكبر معهما
    int Pad => S(28);
    int NavH => S(70);
    int Strip => S(46);   // شريط الأدوات الثابت أعلى القراءة

    Font _titleFont, _subFont, _headFont, _subHeadFont, _bodyFont, _quoteFont, _verseFont, _srcFont, _navFont, _navSmall, _toolFont, _menuFont;
    string _wrapKey;                                        // ما بُني عليه لفّ الأسطر؛ إن لم يتغير لا نعيد القياس
    List<(string Name, Rectangle Bounds)> _accCache;
    bool _fixedLocally, _moved;
    double _scale = 1.0;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool ShowFav { get; set; } = true;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool ShowFontButtons { get; set; } = true;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)] public bool FocusMode { get; set; }
    bool _isFav;

    enum Tool { Fav, Plus, Minus, Chapters, Diacritics, Focus, Print, Quiz }
    readonly Dictionary<Tool, Rectangle> _tools = new();
    Tool? _hoverTool;

    public event Action Prev, Next, Index, ReachedEnd, FavToggled, FocusToggled, DiacriticsToggled;
    public event Action<double> ScaleChanged;
    /// <summary>موضع التمرير (٠–١) بعد توقف التمرير، للحفظ</summary>
    public event Action<double> PositionChanged;
    /// <summary>طلب إضافة علامة (رقم الفقرة، بداية نصها) أو إزالة علامة (رقمها في القاعدة)</summary>
    public event Action<int, string> BookmarkAdd;
    public event Action<int> BookmarkRemove;

    /// <summary>فقرة يُنتقل إليها عند الفتح: نص بحث، أو علامة محفوظة (بداية نصها ورقمها)</summary>
    public record ReadFocus(string Query = null, string Snippet = null, int Block = -1);

    int _highlight = -1;                                   // الفقرة المميّزة بعد البحث أو فتح علامة
    readonly Dictionary<int, int> _marks = new();          // رقم الفقرة ← رقم العلامة في القاعدة
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool BookmarksOn { get; set; } = true;

    readonly System.Windows.Forms.Timer _saveTimer = new() { Interval = 1500 };

    public StoryReader()
    {
        BuildFonts();
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); if (_story != null) PositionChanged?.Invoke(Position); };
    }

    public double Position => ContentHeight <= Height ? 1 : Math.Clamp((ScrollY + Height) / (double)ContentHeight, 0, 1);

    void BuildFonts()
    {
        DisposeFonts();
        float k = (float)_scale;
        _titleFont = Theme.ReadingFont(20f * k, FontStyle.Bold);
        _subFont = Theme.Font(10.5f * k);
        _headFont = Theme.ReadingFont(15f * k, FontStyle.Bold);
        _subHeadFont = Theme.ReadingFont(13.5f * k, FontStyle.Bold);
        _bodyFont = Theme.ReadingFont(13.5f * k);
        _quoteFont = Theme.ReadingFont(13.5f * k);
        _verseFont = Theme.QuranFont(14f * k);
        _srcFont = Theme.Font(9.5f * k);
        _navFont = Theme.Font(11f, FontStyle.Bold);
        _navSmall = Theme.Font(9f);
        _toolFont = Theme.Font(10f, FontStyle.Bold);
        _menuFont = Theme.Font(10.5f);
        _wrapKey = null;
    }

    void DisposeFonts()
    {
        foreach (var f in new[] { _titleFont, _subFont, _headFont, _subHeadFont, _bodyFont, _quoteFont, _verseFont, _srcFont, _navFont, _navSmall, _toolFont, _menuFont })
            f?.Dispose();
    }

    /// <summary>تطبيق مقياس الخط (٠٫٨–١٫٨)</summary>
    public void ApplyScale(double scale)
    {
        scale = Math.Clamp(scale, 0.8, 1.8);
        if (Math.Abs(scale - _scale) < 0.001) return;
        _scale = scale;
        BuildFonts();
        Relayout();
        Invalidate();
    }

    /// <summary>بعد تغيير الخط أو التشكيل أو التباعد من الإعدادات: إعادة التخطيط مع الحفاظ على الموضع</summary>
    public void Restyle()
    {
        double pos = ContentHeight > 0 ? ScrollY / (double)ContentHeight : 0;
        BuildFonts();
        foreach (var b in _blocks) b.Text = ArabicText.Display(b.Raw);
        _wrapKey = null;
        Relayout();
        ScrollTo((int)(pos * ContentHeight));
        Invalidate();
    }

    public double FontScale => _scale;

    const TextFormatFlags Flags = TextFormatFlags.Right | TextFormatFlags.RightToLeft |
                                  TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
    const TextFormatFlags LineFlags = TextFormatFlags.Right | TextFormatFlags.RightToLeft | TextFormatFlags.SingleLine |
                                      TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.NoClipping;
    const TextFormatFlags CenterFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                        TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                                        TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;

    static readonly Regex QuoteRx = new(@"(﴿[^﴾]{12,}﴾(?:\s*\([^)]{2,40}\))?|«[^»]{20,}»)", RegexOptions.Compiled);

    /// <summary>body يُمرَّر منفصلاً (يُقرأ من القاعدة عند الفتح فقط). startPos = نسبة موضع البدء (٠ = البداية)</summary>
    public void SetStory(StoryRow story, string body, string prevTitle, string nextTitle, bool isFav, double startPos,
                         ReadFocus focus = null, IEnumerable<Database.Bookmark> marks = null)
    {
        _highlight = -1;
        _saveTimer.Stop();
        _isFav = isFav;
        _story = story;
        _body = body ?? "";
        _prevTitle = prevTitle;
        _nextTitle = nextTitle;
        _endFired = false;
        _blocks.Clear();
        _wrapKey = null;
        Parse(_body);
        _totalMinutes = ArabicText.ReadingMinutes(_body);
        _fixedLocally = CorrectionPacks.IsFixed(story.Section, story.Ord);
        ResetScroll();
        Relayout();
        SetMarks(marks);
        int target = focus == null ? -1 : FindBlock(focus);
        if (target >= 0) { _highlight = target; ScrollTo(_blocks[target].Y - Strip - 24); }
        else if (startPos > 0.02) ScrollTo((int)(startPos * ContentHeight) - Height);
        // التمرير عند الفتح ليس قراءة: لا يُحفظ ولا يُحسب يوم قراءة حتى يمرر القارئ بنفسه
        _saveTimer.Stop();
        _moved = false;
        Invalidate();
        CheckEnd();
    }

    bool Markable(Block b) => b.Kind is Kind.Para or Kind.Verse or Kind.Hadith;

    /// <summary>بالعلامة: بداية النص أولاً (يبقى صحيحاً لو تغيّر الترتيب)، ثم الرقم. بالبحث: أول فقرة تحتوي الكلمات</summary>
    int FindBlock(ReadFocus f)
    {
        if (!string.IsNullOrEmpty(f.Snippet))
        {
            int i = _blocks.FindIndex(b => b.Raw.StartsWith(f.Snippet, StringComparison.Ordinal));
            if (i >= 0) return i;
        }
        if (f.Block >= 0 && f.Block < _blocks.Count && Markable(_blocks[f.Block])) return f.Block;
        if (!string.IsNullOrWhiteSpace(f.Query))
        {
            string q = ArabicText.Normalize(f.Query).Trim();
            if (q.Length >= 2) return _blocks.FindIndex(b => ArabicText.Normalize(b.Raw).Contains(q));
        }
        return -1;
    }

    /// <summary>ربط العلامات المحفوظة بفقرات النص الحالي</summary>
    public void SetMarks(IEnumerable<Database.Bookmark> marks)
    {
        _marks.Clear();
        foreach (var m in marks ?? Enumerable.Empty<Database.Bookmark>())
        {
            int i = FindBlock(new ReadFocus(Snippet: m.Snippet, Block: m.Block));
            if (i < 0 && m.Block < _blocks.Count) i = m.Block;
            if (i >= 0) _marks[i] = m.Id;
        }
        _accCache = null;
        Invalidate();
    }

    static string SnippetOf(string raw) => raw.Length > 160 ? raw[..160] : raw;

    int BlockAt(Point p)
    {
        int y = p.Y + ScrollY;
        return _blocks.FindIndex(b => Markable(b) && y >= b.Y && y <= b.Y + b.H);
    }

    void ShowBlockMenu(int i, Point at)
    {
        var b = _blocks[i];
        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = _menuFont, Renderer = new ThemedMenuRenderer(), BackColor = Theme.Card };
        if (BookmarksOn)
        {
            if (_marks.TryGetValue(i, out int id))
                menu.Items.Add(new ToolStripMenuItem("إزالة العلامة من هذه الفقرة", null, (_, _) => { _marks.Remove(i); _accCache = null; BookmarkRemove?.Invoke(id); Invalidate(); }) { ForeColor = Theme.Text });
            else
                menu.Items.Add(new ToolStripMenuItem("🔖 ضع علامة على هذه الفقرة", null, (_, _) => BookmarkAdd?.Invoke(i, SnippetOf(b.Raw))) { ForeColor = Theme.Text });
        }
        menu.Items.Add(new ToolStripMenuItem("نسخ الفقرة", null, (_, _) => { try { Clipboard.SetText(b.Raw); } catch { } }) { ForeColor = Theme.Text });
        menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
        menu.Show(this, at);
    }

    public void Clear() { _story = null; _body = ""; _blocks.Clear(); _marks.Clear(); _highlight = -1; _accCache = null; ContentHeight = 0; }

    void Parse(string body)
    {
        var para = new List<string>();
        Block chapter = null;
        var chapterText = new System.Text.StringBuilder();
        void FlushPara()
        {
            if (para.Count == 0) return;
            AddParagraph(string.Join(" ", para));
            para.Clear();
        }
        void CloseChapter() { if (chapter != null) chapter.Minutes = ArabicText.ReadingMinutes(chapterText.ToString()); chapterText.Clear(); }
        void Add(Kind k, string raw) => _blocks.Add(new Block { Kind = k, Raw = raw, Text = ArabicText.Display(raw) });

        foreach (var rawLine in body.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith("### ")) { FlushPara(); Add(Kind.Sub, line[4..].Trim()); continue; }
            if (line.StartsWith("## "))
            {
                FlushPara();
                CloseChapter();
                Add(Kind.Chapter, line[3..].Trim());
                chapter = _blocks[^1];
                continue;
            }
            chapterText.Append(line).Append(' ');
            if (line.StartsWith("المصادر:") || line.StartsWith("مصادر الفصل:")) { FlushPara(); Add(Kind.Sources, line); }
            else if (line.Length == 0) FlushPara();
            else para.Add(line);
        }
        FlushPara();
        CloseChapter();
    }

    void AddParagraph(string text)
    {
        foreach (var piece in QuoteRx.Split(text))
        {
            string t = piece.Trim().TrimStart('،', ',', '.', '؛', ' ');
            if (t.Length == 0 || t.All(ch => char.IsPunctuation(ch) || char.IsWhiteSpace(ch))) continue;
            var kind = t.StartsWith("﴿") ? Kind.Verse : t.StartsWith("«") && t.EndsWith("»") ? Kind.Hadith : Kind.Para;
            _blocks.Add(new Block { Kind = kind, Raw = t, Text = ArabicText.Display(t) });
        }
    }

    /// <summary>عرض العمود: نحو ٧٠ حرفاً عربياً في السطر (يتبع حجم الخط)</summary>
    // يُبنى مرة واحدة لكل تخطيط: يُطلب مع كل رسم وكل ضغطة مفتاح وكل سؤال من قارئ الشاشة
    protected override IReadOnlyList<(string Name, Rectangle Bounds)> AccItems() => _accCache ??=
        _blocks.Select((b, i) => ((b.Kind switch
        {
            Kind.Chapter => "فصل: ", Kind.Sub => "عنوان: ", Kind.Verse => "آية: ", Kind.Hadith => "اقتباس: ", Kind.Sources => "", _ => "",
        }) + b.Text + (_marks.ContainsKey(i) ? ". عليها علامة" : ""), new Rectangle(ColX, b.Y, ColW, b.H))).ToList();

    int ColW => Math.Max(260, Math.Min((int)(_bodyFont.SizeInPoints * DeviceDpi / 72 * 34), Viewport.Width - 2 * Pad));
    int ColX => Viewport.X + (Viewport.Width - ColW) / 2;

    Font FontOf(Kind k) => k switch
    {
        Kind.Chapter => _headFont, Kind.Sub => _subHeadFont, Kind.Verse => _verseFont,
        Kind.Hadith => _quoteFont, Kind.Sources => _srcFont, _ => _bodyFont,
    };

    /// <summary>لفّ النص كلمةً كلمة بعرض ثابت (يحافظ على تشكيل الحروف داخل كل سطر)</summary>
    static List<string> Wrap(string text, Font f, int width)
    {
        var lines = new List<string>();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var line = new System.Text.StringBuilder();
        foreach (var w in words)
        {
            string candidate = line.Length == 0 ? w : line + " " + w;
            if (line.Length > 0 && TextRenderer.MeasureText(candidate, f, Size.Empty, LineFlags).Width > width)
            {
                lines.Add(line.ToString());
                line.Clear().Append(w);
            }
            else { line.Clear().Append(candidate); }
        }
        if (line.Length > 0) lines.Add(line.ToString());
        return lines;
    }

    protected override void Relayout()
    {
        if (_story == null) return;
        int w = ColW;
        int y = S(28) + Strip;
        _titleH = TextRenderer.MeasureText(_story.Title, _titleFont, new Size(w, 2000), Flags).Height;
        y += _titleH + 4;
        string sub = SubLine();
        _subH = sub.Length == 0 ? 0 : TextRenderer.MeasureText(sub, _subFont, new Size(w, 2000), Flags).Height;
        y += _subH + (_subH > 0 ? 8 : 0) + 22;

        // تغيير الارتفاع وحده، أو العرض والعمود عند حده الأقصى، لا يغيّر الأسطر: لا داعي لآلاف القياسات
        string key = $"{w}|{Settings.LineSpacing}|{DeviceDpi}";
        bool rewrap = key != _wrapKey;
        _wrapKey = key;
        _accCache = null;
        foreach (var b in _blocks)
        {
            var f = FontOf(b.Kind);
            bool boxed = b.Kind is Kind.Verse or Kind.Hadith or Kind.Sources;
            int tw = boxed ? w - S(56) : w;
            if (rewrap)
            {
                b.LineH = (int)Math.Round(f.Height * (b.Kind is Kind.Chapter or Kind.Sub ? 1.0 : Settings.LineSpacing));
                b.Lines = Wrap(b.Text, f, tw);
            }
            int h = b.Lines.Count * b.LineH;
            if (b.Kind == Kind.Chapter) y += 18;
            if (b.Kind == Kind.Sub) y += 6;
            b.Y = y;
            b.H = boxed ? h + S(28) : h;
            y += b.H + (b.Kind == Kind.Chapter ? 12 : b.Kind == Kind.Sub ? 6 : (int)(_bodyFont.Height * 0.6));
        }

        y += 10;
        _srcY = y;
        string src = SrcLine();
        _srcH = src.Length == 0 ? 0 : TextRenderer.MeasureText(src, _srcFont, new Size(w - S(36), 2000), Flags).Height + S(30);
        y += _srcH + 28;

        _navY = y;
        int gap = S(12), bw = (w - 2 * gap) / 3, x0 = ColX;
        // السابق في اليمين (RTL)، التالي في اليسار
        _prevBtn = new Rectangle(x0 + w - bw, y, bw, NavH);
        _indexBtn = new Rectangle(x0 + bw + gap, y, bw, NavH);
        _nextBtn = new Rectangle(x0, y, bw, NavH);
        ContentHeight = y + NavH + 48;
        LayoutTools();
    }

    void LayoutTools()
    {
        _tools.Clear();
        var wanted = new List<Tool>();
        if (_blocks.Any(b => b.Kind == Kind.Chapter)) wanted.Add(Tool.Chapters);
        if (ShowFav) wanted.Add(Tool.Fav);
        wanted.Add(Tool.Diacritics);
        wanted.Add(Tool.Print);
        if (_story != null && Quiz.For(_story.Section, _story.Ord).Count > 0) wanted.Add(Tool.Quiz);
        wanted.Add(Tool.Focus);
        if (ShowFontButtons) { wanted.Add(Tool.Plus); wanted.Add(Tool.Minus); }

        int gap = S(6), y = S(6), h = Strip - S(12);
        // العرض من قياس النص نفسه (بأطول حالتيه) فلا يُقص عند ١٥٠٪ أو ٢٠٠٪
        int Width(Tool t, bool compact) =>
            Math.Max(S(44), Variants(t, compact).Max(x => TextRenderer.MeasureText(x, _toolFont).Width) + S(22));
        int Need(bool compact) => wanted.Sum(t => Width(t, compact) + gap) + (ShowFontButtons ? S(54) : 0);
        // لا يتسع الشريط (نافذة ضيقة أو خط كبير)؟ أيقونات فقط، والاسم الكامل في تلميح عند المرور
        _compactTools = Need(false) > Viewport.Width - S(24);
        int right = Viewport.Right - S(12);
        foreach (var t in wanted)
        {
            int width = Width(t, _compactTools);
            _tools[t] = new Rectangle(right - width, y, width, h);
            right -= width + gap;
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

    Tool? ToolAt(Point p)
    {
        if (p.Y > Strip) return null;
        foreach (var (t, r) in _tools) if (r.Contains(p)) return t;
        return null;
    }

    bool _compactTools;
    readonly ToolTip _toolTip = new();

    /// <summary>كل نصوص الزر الممكنة (لحساب عرض ثابت لا يتغير عند الضغط)</summary>
    string[] Variants(Tool t, bool compact) => t switch
    {
        Tool.Fav => new[] { ToolText(t, compact, on: true), ToolText(t, compact, on: false) },
        Tool.Focus => new[] { ToolText(t, compact, on: true), ToolText(t, compact, on: false) },
        Tool.Diacritics => new[] { ToolText(t, compact, on: true) },
        _ => new[] { ToolText(t, compact) },
    };

    string ToolText(Tool t) => ToolText(t, _compactTools);

    string ToolText(Tool t, bool compact, bool? on = null) => t switch
    {
        Tool.Fav => (on ?? _isFav) ? (compact ? "★" : "★ في المفضلة") : (compact ? "☆" : "☆ المفضلة"),
        Tool.Plus => "أ +",
        Tool.Minus => "أ −",
        Tool.Chapters => compact ? "☰" : "☰ الفصول",
        Tool.Diacritics => (on ?? Settings.ShowDiacritics) ? (compact ? "تشكيل ✓" : "التشكيل ✓") : (compact ? "تشكيل" : "التشكيل"),
        Tool.Focus => (on ?? FocusMode) ? (compact ? "✕" : "✕ إنهاء التركيز") : (compact ? "⛶" : "⛶ وضع التركيز"),
        Tool.Print => compact ? "🖨" : "🖨 طباعة",
        Tool.Quiz => compact ? "✎" : "✎ اختبر نفسك",
        _ => "",
    };

    void DrawTools(Graphics g)
    {
        // شريط ثابت يغطي ما يمر تحته من النص
        using (var br = new SolidBrush(Theme.Bg)) g.FillRectangle(br, 0, 0, Width, Strip);
        using (var pen = new Pen(Theme.Border)) g.DrawLine(pen, 0, Strip - 1, Width, Strip - 1);
        foreach (var (t, r) in _tools)
        {
            bool on = t == Tool.Fav && _isFav || t == Tool.Focus && FocusMode;
            using var path = Theme.RoundRect(r, Ui.Radius);
            using (var br = new SolidBrush(on ? Theme.Gold : _hoverTool == t ? Theme.CardHover : Theme.Card)) g.FillPath(br, path);
            TextRenderer.DrawText(g, ToolText(t), _toolFont, r, on ? Theme.OnGold : Theme.Text, CenterFlags);
        }
        if (_tools.TryGetValue(Tool.Minus, out var m))
            TextRenderer.DrawText(g, ArabicText.Num((int)Math.Round(_scale * 100)) + "٪", _navSmall,
                new Rectangle(m.X - S(50), m.Y, S(46), m.Height), Theme.SubText, CenterFlags);
        // شريط التقدم في القراءة أسفل شريط الأدوات
        if (ContentHeight > Height)
        {
            int pw = (int)(Width * Position);
            using var br = new SolidBrush(Theme.Accent);
            g.FillRectangle(br, Width - pw, Strip - S(3), pw, S(3));
        }
    }

    string SubLine()
    {
        string sub = string.IsNullOrWhiteSpace(_story?.Subtitle) ? "" : _story.Subtitle;
        if (Settings.ShowReadingTime && _totalMinutes > 0)
        {
            int chapters = _blocks.Count(b => b.Kind == Kind.Chapter);
            sub += (sub.Length > 0 ? "  ·  " : "") + (_totalMinutes == 1 ? "⏱ نحو دقيقة قراءة" : $"⏱ نحو {ArabicText.Num(_totalMinutes)} {(_totalMinutes <= 10 ? "دقائق" : "دقيقة")} قراءة") +
                   (chapters == 2 ? "  ·  فصلان" : chapters > 2 ? $"  ·  {ArabicText.Num(chapters)} {(chapters <= 10 ? "فصول" : "فصلاً")}" : "");
        }
        if (_fixedLocally) sub += (sub.Length > 0 ? "  ·  " : "") + "✎ نص مصحَّح على هذا الجهاز (حزمة تصحيح)";
        return sub;
    }

    string SrcLine() => string.IsNullOrWhiteSpace(_story?.Source) ? "" : "المراجع والتوثيق: " + _story.Source.Trim().Trim('[', ']').Replace("المصدر: ", "");

    protected override void OnScrolled()
    {
        _moved = true;
        CheckEnd();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    void CheckEnd()
    {
        if (_endFired || _story == null) return;
        if (ScrollY + Height >= ContentHeight - 160)
        {
            _endFired = true;
            ReachedEnd?.Invoke();
        }
    }

    /// <summary>يُستدعى عند مغادرة القصة: يحفظ الموضع فوراً</summary>
    public void FlushPosition()
    {
        _saveTimer.Stop();
        if (_story != null && _moved) PositionChanged?.Invoke(Position);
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
        var t = ToolAt(e.Location);
        if (t != _hoverTool)
        {
            _hoverTool = t;
            _toolTip.SetToolTip(this, t != null && _compactTools ? ToolText(t.Value, compact: false) : null);
            Invalidate();
        }
        if (t != null) { Cursor = Cursors.Hand; return; }
        int h = BtnAt(e.Location);
        if (h != _hoverBtn) { _hoverBtn = h; Invalidate(); }
        Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Right && e.Y > Strip)
        {
            int bi = BlockAt(e.Location);
            if (bi >= 0) ShowBlockMenu(bi, e.Location);
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        switch (ToolAt(e.Location))
        {
            case Tool.Fav: _isFav = !_isFav; FavToggled?.Invoke(); Invalidate(); return;
            case Tool.Plus: ChangeScale(+0.1); return;
            case Tool.Minus: ChangeScale(-0.1); return;
            case Tool.Chapters: ShowChapters(); return;
            case Tool.Diacritics: DiacriticsToggled?.Invoke(); return;
            case Tool.Focus: FocusToggled?.Invoke(); return;
            case Tool.Print: ShowPrintMenu(); return;
            case Tool.Quiz:
                using (var q = new QuizForm(_story.Title, Quiz.For(_story.Section, _story.Ord))) q.ShowDialog(FindForm());
                return;
        }
        if (e.Y <= Strip) return;
        switch (BtnAt(e.Location))
        {
            case 0: Prev?.Invoke(); break;
            case 1: Index?.Invoke(); break;
            case 2: Next?.Invoke(); break;
        }
    }

    /// <summary>طباعة الفصل الحالي أو القصة كاملة (والحفظ PDF من نافذة الطباعة)</summary>
    void ShowPrintMenu()
    {
        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = _menuFont, Renderer = new ThemedMenuRenderer(), BackColor = Theme.Card };
        int cur = _blocks.FindLastIndex(b => b.Kind == Kind.Chapter && b.Y <= ScrollY + Strip + 40);
        if (cur >= 0)
            menu.Items.Add(new ToolStripMenuItem("طباعة الفصل الحالي: " + _blocks[cur].Text, null, (_, _) => Print(chapterFrom: cur)) { ForeColor = Theme.Text });
        menu.Items.Add(new ToolStripMenuItem("طباعة القصة كاملة", null, (_, _) => Print(chapterFrom: -1)) { ForeColor = Theme.Text });
        menu.Items.Add(new ToolStripMenuItem("للحفظ PDF اختر «Microsoft Print to PDF» كطابعة") { Enabled = false });
        menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
        var r = _tools[Tool.Print];
        menu.Show(this, new Point(r.Right, r.Bottom + 2), ToolStripDropDownDirection.BelowLeft);
    }

    internal void Print(int chapterFrom, string pdfPath = null)
    {
        if (_story == null) return;
        IEnumerable<Block> range = _blocks;
        if (chapterFrom >= 0)
            range = _blocks.Skip(chapterFrom).TakeWhile((b, i) => i == 0 || b.Kind != Kind.Chapter);
        var blocks = range.Select(b => new StoryPrinter.Block(b.Text, b.Kind switch
        {
            Kind.Chapter => StoryPrinter.Style.Chapter, Kind.Sub => StoryPrinter.Style.Sub, Kind.Verse => StoryPrinter.Style.Verse,
            Kind.Hadith => StoryPrinter.Style.Quote, Kind.Sources => StoryPrinter.Style.Sources, _ => StoryPrinter.Style.Para,
        })).ToList();
        if (chapterFrom < 0 && SrcLine().Length > 0) blocks.Add(new(SrcLine(), StoryPrinter.Style.Sources));
        StoryPrinter.Print(FindForm(), _story.Title, _story.Subtitle, blocks, pdfPath);
    }

    /// <summary>فهرس الفصول: قائمة بالعناوين ووقت قراءة كل فصل، والنقر ينقل إليه</summary>
    public void ShowChapters()
    {
        var chapters = _blocks.Where(b => b.Kind == Kind.Chapter).ToList();
        if (chapters.Count == 0 && _marks.Count == 0) return;
        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = _menuFont, Renderer = new ThemedMenuRenderer(), BackColor = Theme.Card };
        int current = chapters.FindLastIndex(b => b.Y <= ScrollY + Strip + 40);
        for (int i = 0; i < chapters.Count; i++)
        {
            var b = chapters[i];
            string time = Settings.ShowReadingTime && b.Minutes > 0 ? $"   ({ArabicText.Num(b.Minutes)} د)" : "";
            var item = new ToolStripMenuItem($"{ArabicText.Num(i + 1)}. {b.Text}{time}") { ForeColor = Theme.Text, Checked = i == current };
            item.Click += (_, _) => ScrollTo(b.Y - Strip - 12);
            menu.Items.Add(item);
        }
        // علامات هذه القصة في آخر القائمة
        if (BookmarksOn && _marks.Count > 0)
        {
            if (menu.Items.Count > 0) menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("العلامات 🔖") { Enabled = false });
            foreach (var i in _marks.Keys.Where(k => k < _blocks.Count).OrderBy(k => k))
            {
                var b = _blocks[i];
                string t = b.Text.Length > 60 ? b.Text[..60] + "…" : b.Text;
                var item = new ToolStripMenuItem("🔖 " + t) { ForeColor = Theme.Text };
                item.Click += (_, _) => { _highlight = i; ScrollTo(b.Y - Strip - 24); Invalidate(); };
                menu.Items.Add(item);
            }
        }
        menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
        var r = _tools[Tool.Chapters];
        menu.Show(this, new Point(r.Right, r.Bottom + 2), ToolStripDropDownDirection.BelowLeft);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space) ScrollTo(ScrollY + (e.Shift ? -1 : 1) * (Height - Strip) * 9 / 10);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Space or (Keys.Space | Keys.Shift) || base.IsInputKey(keyData);

    protected override void DrawContent(Graphics g)
    {
        if (_story == null) return;
        int w = ColW, x = ColX, sy = ScrollY;

        int y = S(28) + Strip - sy;
        TextRenderer.DrawText(g, _story.Title, _titleFont, new Rectangle(x, y, w, _titleH), Theme.Gold, Flags);
        y += _titleH + 4;
        string sub = SubLine();
        if (sub.Length > 0)
        {
            TextRenderer.DrawText(g, sub, _subFont, new Rectangle(x, y, w, _subH), Theme.SubText, Flags);
            y += _subH + 8;
        }
        using (var pen = new Pen(Theme.Gold, 1.5f))
            g.DrawLine(pen, x + w - 90, y + 8, x + w, y + 8);

        for (int bi = 0; bi < _blocks.Count; bi++)
        {
            var b = _blocks[bi];
            int by = b.Y - sy;
            if (by + b.H < 0 || by > Height) continue;
            // الفقرة المطلوبة (من البحث أو العلامة) بخلفية التحديد الموحّدة
            if (bi == _highlight) Ui.DrawSelection(g, new Rectangle(x - 12, by - 6, w + 18, b.H + 12), true, false);
            // شريط العلامة في الهامش الأيمن
            if (BookmarksOn && _marks.ContainsKey(bi))
            {
                using var br = new SolidBrush(Theme.Gold);
                g.FillPolygon(br, new[] { new Point(x + w + 10, by), new Point(x + w + 20, by), new Point(x + w + 20, by + 22), new Point(x + w + 15, by + 16), new Point(x + w + 10, by + 22) });
            }
            switch (b.Kind)
            {
                case Kind.Chapter:
                    DrawLines(g, b, x, by, w, Theme.Gold);
                    using (var pen = new Pen(Theme.Border)) g.DrawLine(pen, x, by + b.H + 4, x + w, by + b.H + 4);
                    break;
                case Kind.Sub: DrawLines(g, b, x, by, w, Theme.Gold); break;
                case Kind.Para: DrawLines(g, b, x, by, w, Theme.Text); break;
                default: DrawQuote(g, b, new Rectangle(x, by, w, b.H)); break;
            }
            // إطار رفيع فوق الفقرة المطلوبة (صناديق الآيات تغطي خلفية التحديد)
            if (bi == _highlight)
                using (var pen = new Pen(Theme.Accent, 2f))
                using (var path = Theme.RoundRect(new Rectangle(x - 12, by - 6, w + 18, b.H + 12), Ui.Radius))
                    g.DrawPath(pen, path);
        }

        if (_srcH > 0)
        {
            var r = new Rectangle(x, _srcY - sy, w, _srcH);
            using (var path = Theme.RoundRect(r, 10))
            using (var br = new SolidBrush(Theme.Sidebar)) g.FillPath(br, path);
            TextRenderer.DrawText(g, SrcLine(), _srcFont, new Rectangle(r.X + 18, r.Y + 15, r.Width - 36, r.Height - 30), Theme.SubText, Flags);
        }

        string[] labels = { "السابق", "الفهرس", "التالي" };
        string[] subs = { _prevTitle, "", _nextTitle };
        var btns = Btns;
        for (int i = 0; i < 3; i++)
        {
            var r = new Rectangle(btns[i].X, btns[i].Y - sy, btns[i].Width, btns[i].Height);
            if (r.Bottom < 0 || r.Y > Height) continue;
            bool on = BtnEnabled(i), hot = i == _hoverBtn;
            using (var path = Theme.RoundRect(r, 12))
            {
                using var br = new SolidBrush(i == 1 ? Theme.Gold : hot ? Theme.CardHover : Theme.Card);
                g.FillPath(br, path);
                if (i != 1) { using var pen = new Pen(on ? Theme.Gold : Theme.Border, hot ? 2f : 1.2f); g.DrawPath(pen, path); }
            }
            var fg = i == 1 ? Theme.OnGold : on ? Theme.Text : Theme.SubText;
            string text = i == 0 ? "→ " + labels[i] : i == 2 ? labels[i] + " ←" : labels[i];
            TextRenderer.DrawText(g, text, _navFont,
                i == 1 ? new Rectangle(r.X + S(6), r.Y, r.Width - S(12), r.Height) : new Rectangle(r.X + S(6), r.Y + S(8), r.Width - S(12), _navFont.Height), fg, CenterFlags);
            string s2 = subs[i] ?? "";
            if (s2.Length > 0)
                TextRenderer.DrawText(g, s2, _navSmall, new Rectangle(r.X + S(8), r.Y + S(8) + _navFont.Height, r.Width - S(16), _navSmall.Height), Theme.SubText, CenterFlags);
        }
        DrawTools(g);
    }

    void DrawLines(Graphics g, Block b, int x, int y, int w, Color color)
    {
        var f = FontOf(b.Kind);
        for (int i = 0; i < b.Lines.Count; i++)
        {
            int ly = y + i * b.LineH;
            if (ly + b.LineH < 0 || ly > Height) continue;
            // التباعد الإضافي يوزَّع فوق السطر وتحته بالتساوي
            int off = (b.LineH - f.Height) / 2;
            TextRenderer.DrawText(g, b.Lines[i], f, new Rectangle(x, ly + off, w, f.Height), color, LineFlags);
        }
    }

    void DrawQuote(Graphics g, Block b, Rectangle r)
    {
        bool verse = b.Kind == Kind.Verse, src = b.Kind == Kind.Sources;
        using (var path = Theme.RoundRect(r, 12))
        {
            using var br = new SolidBrush(verse ? Theme.VerseBg : Theme.Sidebar);
            g.FillPath(br, path);
        }
        if (!src)
            using (var bar = new SolidBrush(verse ? Theme.Gold : Theme.Success))
                g.FillRectangle(bar, r.Right - 6, r.Y + 12, 4, r.Height - 24);
        // Amiri يحجز مساحة كبيرة فوق الحروف لعلامات المصحف؛ نرفع الآية قليلاً لتتوسط صندوقها
        int lift = verse ? FontOf(Kind.Verse).Height / 9 : 0;
        DrawLines(g, b, r.X + S(24), r.Y + S(14) - lift, r.Width - S(56), src ? Theme.SubText : verse ? Theme.VerseText : Theme.Text);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { DisposeFonts(); _saveTimer.Dispose(); _toolTip.Dispose(); }
        base.Dispose(disposing);
    }
}
