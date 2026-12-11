namespace Thaghr;

/// <summary>
/// النافذة الرئيسية: شريط أقسام يميناً، وترويسة (عنوان + بحث + تبويبات)، والمحتوى.
/// اختصارات: Ctrl+F بحث، Ctrl+, الإعدادات، F11 وضع التركيز، Esc للخروج من وضع التركيز/البحث/القصة،
/// Ctrl+1..9 الأقسام.
/// </summary>
public class MainForm : Form
{
    public bool ExitRequested;

    readonly Action _openSettings;
    readonly HomeView _home = new() { Dock = DockStyle.Fill };
    readonly ContentView _view = new() { Dock = DockStyle.Fill, Visible = false };
    readonly StoryGrid _grid = new() { Dock = DockStyle.Fill, Visible = false };
    readonly StoryReader _reader = new() { Dock = DockStyle.Fill, Visible = false };
    readonly TasbihPanel _tasbih = new() { Dock = DockStyle.Fill, Visible = false };
    readonly Panel _header = new() { Dock = DockStyle.Top, Height = 64 };
    readonly Panel _sidebar = new() { Dock = DockStyle.Right, Width = 220 };
    readonly TitleLabel _title = new();
    readonly TextBox _search = new();
    readonly Label _hint = new();
    readonly UiButton _back = new("→ الفهرس");
    readonly UiButton _continue = new("أكمل من حيث توقفت");
    readonly UiButton _favFilter = new("☆ المفضلة فقط");
    bool _favOnly, _focus;
    readonly FlowLayoutPanel _tabs = new();
    readonly FlowLayoutPanel _subTabs = new();
    readonly List<NavItem> _nav = new();
    readonly List<NavItem> _tabButtons = new();
    readonly List<NavItem> _subButtons = new();
    readonly List<Control> _sidebarItems = new();

    public const string Home = "home", Favorites = "favorites", Tasbih = "tasbih";

    static readonly (string Text, string Key)[] Sections =
    {
        ("اليوم", Home),
        ("الأذكار والأدعية", Database.Adhkar),
        ("قصص الأنبياء", Database.Prophets),
        ("قصص للأطفال", Database.Kids),
        ("السيرة النبوية", Database.Seerah),
        ("البطولات الإسلامية", Database.Battles),
        ("رفيق الميدان", Database.Companion),
        ("المفضلة", Favorites),
        ("السبحة", Tasbih),
    };

    static readonly (string Text, string Key)[] AdhkarTabs =
    {
        ("الصباح", "morning"), ("المساء", "evening"), ("بعد الصلاة", "prayer"),
        ("النوم", "sleep"), ("الاستيقاظ", "wake"), ("أدعية مختارة", "dua"),
    };

    string _section = Home;
    string _tab = "morning";
    string _duaCat;                  // null = كل الأدعية
    List<StoryRow> _stories = new(); // فهرس القسم الحالي (بلا النصوص الكاملة)
    StoryRow _story;                 // القصة المفتوحة

    public MainForm(Action openSettings)
    {
        _openSettings = openSettings;

        Text = "ثغر";
        Icon = Theme.AppIcon;
        Size = new Size(1120, 740);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;
        LoadBounds();
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = false;   // الترتيب يدوي (Dock يمين للشريط) فلا نقلب الإحداثيات
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Font(11f);
        DoubleBuffered = true;
        KeyPreview = true;

        BuildSidebar();
        BuildHeader();

        // ترتيب الإضافة مهم في الـ Docking: المحتوى أولاً ثم الحواف
        Controls.Add(_reader);
        Controls.Add(_grid);
        Controls.Add(_tasbih);
        Controls.Add(_view);
        Controls.Add(_home);
        Controls.Add(_header);
        Controls.Add(_sidebar);

        int h = DateTime.Now.Hour;
        _tab = h < 12 ? "morning" : h < 21 ? "evening" : "sleep";

        _view.Copied += () => FlashHint("تم النسخ ✓");
        _view.FavToggled += it =>
        {
            bool now = !Database.IsFav("item", it.Id);
            Database.SetFav("item", it.Id, now);
            FlashHint(now ? "أُضيف إلى المفضلة ★" : "أُزيل من المفضلة");
            LoadItems(keepScroll: true);
        };
        _grid.Selected += it => OpenStory(it.Ord, resume: true);
        // نتيجة بحث أو قصة في المفضلة: تُفتح القصة عند الفقرة المطابقة. علامة فقرة: تُفتح عند الفقرة نفسها
        _view.Opened += it =>
        {
            if (it.Category == ContentView.BookmarkCategory)
            {
                var b = Database.Bookmarks().FirstOrDefault(x => x.Id == it.Id);
                if (b != null) OpenAt(b.Section, b.Ord, new StoryReader.ReadFocus(Snippet: b.Snippet, Block: b.Block));
            }
            else if (IsStorySection(it.Category))
            {
                string q = _search.Text.Trim();
                OpenAt(it.Category, -it.Id, q.Length >= 2 ? new StoryReader.ReadFocus(Query: q) : null);
            }
        };
        _view.BookmarkRemove += it => { Database.RemoveBookmark(it.Id); FlashHint("حُذفت العلامة"); LoadItems(keepScroll: true); };
        _reader.BookmarkAdd += (block, snippet) =>
        {
            if (_story == null) return;
            Database.AddBookmark(_story.Section, _story.Ord, block, snippet);
            _reader.SetMarks(Database.Bookmarks(_story.Section, _story.Ord));
            FlashHint("وُضعت علامة 🔖 تجدها في «المفضلة» وقائمة الفصول");
        };
        _reader.BookmarkRemove += id => { Database.RemoveBookmark(id); FlashHint("حُذفت العلامة"); };
        _grid.ContextRequested += ShowItemMenu;
        _reader.Prev += () => Step(-1);
        _reader.Next += () => Step(+1);
        _reader.Index += CloseStory;
        _reader.FavToggled += ToggleCurrentFav;
        _reader.ScaleChanged += sc => { if (_story?.Section != Database.Kids) Settings.SaveReaderScale(sc); };
        _reader.FocusToggled += () => SetFocusMode(!_focus);
        _reader.DiacriticsToggled += () => { Settings.ShowDiacritics = !Settings.ShowDiacritics; Settings.Save(); };
        _reader.PositionChanged += pos =>
        {
            if (_story != null && Settings.IsTracked(_story.Section)) Database.SaveReading(_story.Section, _story.Ord, pos);
        };
        _reader.ReachedEnd += () =>
        {
            if (_story == null || !Settings.IsTracked(_story.Section)) return;
            Database.MarkRead(_story.Section, _story.Ord);
        };

        Resize += (_, _) => AdaptSidebar();
        ShowSection(Home);
        AdaptSidebar();
    }

    public string CurrentSection => _section == Database.Adhkar ? "adhkar:" + _tab : _section;

    // ───────────── لوحة المفاتيح ─────────────

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.F:
                if (_focus) SetFocusMode(false);
                _search.Focus(); _search.SelectAll(); return true;
            case Keys.Control | Keys.Oemcomma:
                _openSettings?.Invoke(); return true;
            case Keys.F11:
                if (_story != null) SetFocusMode(!_focus); return true;
            case Keys.Escape:
                if (_focus) SetFocusMode(false);
                else if (_search.Text.Length > 0) _search.Text = "";
                else if (_story != null) CloseStory();
                else return base.ProcessCmdKey(ref msg, keyData);
                return true;
        }
        if ((keyData & Keys.Control) != 0)
        {
            int n = (keyData & Keys.KeyCode) - Keys.D1;
            if (n >= 0 && n < Sections.Length && (Sections[n].Key != Database.Kids || Settings.KidsMode)) { ShowSection(Sections[n].Key); return true; }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>وضع التركيز: القراءة بملء النافذة بلا شريط جانبي ولا ترويسة</summary>
    void SetFocusMode(bool on)
    {
        _focus = on && _story != null;
        _sidebar.Visible = !_focus;
        _header.Visible = !_focus;
        _reader.FocusMode = _focus;
        _reader.RefreshTools(Settings.FavoritesEnabled, Settings.FontButtons);
        _reader.Focus();
    }

    // ───────────── الشريط الجانبي ─────────────

    void BuildSidebar()
    {
        _sidebar.BackColor = Theme.Sidebar;
        var logo = new LogoBox { Size = new Size(48, 48) };
        var name = new Label { Text = "ثغر", Font = Theme.Font(18f, FontStyle.Bold), ForeColor = Theme.Gold, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
        var sub = new Label { Text = "اذكر ربك وكن على ثغرك", Font = Theme.Font(9.5f), ForeColor = Theme.SubText, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
        _sidebar.Controls.AddRange(new Control[] { logo, name, sub });
        _sidebarItems.AddRange(new Control[] { logo, name, sub });

        foreach (var (text, key) in Sections)
        {
            var b = new NavItem(text) { Tag = key, TabIndex = _nav.Count };
            b.Click += (_, _) => ShowSection(key);
            _sidebar.Controls.Add(b);
            _nav.Add(b);
            _sidebarItems.Add(b);
        }

        var settings = new NavItem("⚙ الإعدادات") { Anchor = AnchorStyles.Bottom | AnchorStyles.Right, TabIndex = 50 };
        settings.Click += (_, _) => _openSettings?.Invoke();
        _sidebar.Controls.Add(settings);
        _sidebarItems.Add(settings);
    }

    /// <summary>عرض الشريط الجانبي نحو خُمس النافذة بين ١٨٠ و٢٤٠ بكسل، والعناصر بارتفاع الخط الحالي</summary>
    void AdaptSidebar()
    {
        int w = Math.Clamp(ClientSize.Width / 5, 180, 240);
        _sidebar.Width = w;
        var logo = _sidebarItems[0];
        logo.Location = new Point((w - logo.Width) / 2, 16);
        int nameH = _sidebarItems[1].Font.Height + 6, subH = _sidebarItems[2].Font.Height + 4;
        _sidebarItems[1].Bounds = new Rectangle(0, 68, w, nameH);
        _sidebarItems[2].Bounds = new Rectangle(0, 68 + nameH, w, subH);
        int itemH = _nav[0].Font.Height + 18;
        int y = 68 + nameH + subH + 16;
        // قسم الأطفال يظهر عند تفعيله فقط. لا نقرأ b.Visible: تُرجع false والنافذة لم تظهر بعد
        bool Shown(NavItem b) => (string)b.Tag != Database.Kids || Settings.KidsMode;
        // نافذة قصيرة مع خط كبير: نقلّص الهوامش داخل العناصر بدل أن يغطي زر الإعدادات آخر قسم
        int count = _nav.Count(Shown), room = _sidebar.ClientSize.Height - itemH - 14 - 8 - y;
        if (count > 0 && count * (itemH + 4) > room) itemH = Math.Max(_nav[0].Font.Height + 4, room / count - 4);
        foreach (var b in _nav)
        {
            bool show = Shown(b);
            b.Visible = show;
            if (!show) continue;
            b.Bounds = new Rectangle(8, y, w - 16, itemH);
            y += itemH + 4;
        }
        var settings = _sidebarItems[^1];
        settings.Bounds = new Rectangle(8, _sidebar.ClientSize.Height - itemH - 14, w - 16, itemH);
    }

    // ───────────── الترويسة ─────────────

    NavItem MakeChip(string text, object tag, Action click)
    {
        var b = new NavItem(text) { Tag = tag, Margin = new Padding(4, 0, 4, 0) };
        b.Font = Theme.Font(10.5f, FontStyle.Bold);
        b.Size = new Size(TextRenderer.MeasureText(text, b.Font).Width + 40, b.Font.Height + 14);
        b.Click += (_, _) => click();
        return b;
    }

    void BuildHeader()
    {
        _header.BackColor = Theme.Bg;
        _title.Font = Theme.Font(16.5f, FontStyle.Bold);
        _title.ForeColor = Theme.Text;
        _title.AutoSize = false;
        _title.AutoEllipsis = true;
        _title.UseMnemonic = false;
        _title.TextAlign = ContentAlignment.MiddleLeft;   // مع RightToLeft = Yes يصير «يسار» = يمين الشاشة
        _title.Dock = DockStyle.Top;
        _title.Height = Math.Max(56, _title.Font.Height + 22);


        _tabs.Dock = DockStyle.Fill;
        _tabs.RightToLeft = RightToLeft.Yes;
        _tabs.FlowDirection = FlowDirection.RightToLeft;
        _tabs.Padding = new Padding(16, 2, 16, 0);
        _tabs.WrapContents = false;
        _tabs.BackColor = Theme.Bg;
        foreach (var (text, key) in AdhkarTabs)
        {
            var tb = MakeChip(text, key, () => { _tab = key; LoadItems(); RefreshStyles(); });
            _tabs.Controls.Add(tb);
            _tabButtons.Add(tb);
        }

        _subTabs.Dock = DockStyle.Bottom;
        _subTabs.RightToLeft = RightToLeft.Yes;
        _subTabs.FlowDirection = FlowDirection.RightToLeft;
        _subTabs.Padding = new Padding(16, 2, 16, 0);
        _subTabs.WrapContents = true;
        _subTabs.AutoSize = false;
        _subTabs.Visible = false;
        _subTabs.BackColor = Theme.Bg;

        _search.Font = Theme.Font(10.5f);
        _search.Width = 240;
        _search.BackColor = Theme.Card;
        _search.ForeColor = Theme.Text;
        _search.BorderStyle = BorderStyle.FixedSingle;
        _search.RightToLeft = RightToLeft.Yes;
        _search.PlaceholderText = "ابحث في كل الأقسام… (Ctrl+F)";
        _search.AccessibleName = "بحث";
        // البحث بعد توقف الكتابة ٣٠٠ مللي ثانية، لا مع كل حرف (يمر على كل نصوص القصص)
        _searchTimer.Tick += (_, _) => { _searchTimer.Stop(); LoadItems(); };
        _search.TextChanged += (_, _) =>
        {
            _searchTimer.Stop();
            if (_search.Text.Trim().Length < 2) LoadItems(); else _searchTimer.Start();
        };

        _hint.AutoSize = true;
        _hint.Font = Theme.Font(10f);
        _hint.ForeColor = Theme.Gold;

        _back.Visible = false;
        _back.Click += (_, _) => CloseStory();
        _continue.Visible = false;
        _continue.Click += (_, _) =>
        {
            int last = Database.LastOrd(_section);
            if (last >= 0) OpenStory(last, resume: true);
        };
        _favFilter.Visible = false;
        _favFilter.Click += (_, _) => { _favOnly = !_favOnly; LoadItems(); };

        foreach (var c in new Control[] { _search, _back, _continue, _favFilter, _hint })
        {
            _title.Controls.Add(c);
            c.VisibleChanged += (_, _) => PlaceHeaderControls();   // Visible يُقرأ false والنافذة مخفية؛ نعيد الترتيب عند الظهور
        }
        _title.Resize += (_, _) => PlaceHeaderControls();
        _title.TextChanged += (_, _) => PlaceHeaderControls();

        _header.Controls.Add(_tabs);
        _header.Controls.Add(_subTabs);
        _header.Controls.Add(_title);
    }

    /// <summary>البحث في أقصى اليسار، ثم الأزرار؛ كلها في منتصف شريط العنوان عمودياً</summary>
    void PlaceHeaderControls()
    {
        int mid = _title.Height / 2;
        int titleW = TextRenderer.MeasureText(_title.Text, _title.Font).Width + 24;
        // النافذة الضيقة: تقصر عناوين الأزرار أولاً، ثم يصغر مربع البحث (حتى ١٤٠)، فيبقى العنوان مقروءاً
        void Label(UiButton b, string text, string full)
        {
            b.Text = text;
            b.AccessibleName = full;
            b.Width = TextRenderer.MeasureText(text, b.Font).Width + 36;
        }
        string fav = _favOnly ? "★ كل القصص" : "☆ المفضلة فقط";
        Label(_continue, "أكمل من حيث توقفت", "أكمل من حيث توقفت");
        Label(_favFilter, fav, fav);
        int Buttons() => new Control[] { _back, _continue, _favFilter }.Where(b => b.Visible).Sum(b => b.Width + 8);
        if (_title.Width - titleW - Buttons() - 32 < 240)
        {
            Label(_continue, "أكمل ←", "أكمل من حيث توقفت");
            Label(_favFilter, _favOnly ? "★ الكل" : "☆", fav);
        }
        int buttons = Buttons();
        _search.Width = Math.Clamp(_title.Width - titleW - buttons - 32, 140, 240);
        int x = 20;
        _search.Location = new Point(x, mid - _search.Height / 2);
        x += _search.Width + 12;
        foreach (var b in new Control[] { _back, _continue, _favFilter })
        {
            if (!b.Visible) continue;
            b.Location = new Point(x, mid - b.Height / 2);
            x += b.Width + 8;
        }
        _hint.Location = new Point(x + 8, mid - _hint.Height / 2);
        if (_title.Reserve != x + 8) { _title.Reserve = x + 8; _title.Invalidate(); }
    }

    readonly System.Windows.Forms.Timer _hintTimer = new() { Interval = 1800 };
    readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 300 };

    void FlashHint(string text)
    {
        _hint.Text = text;
        PlaceHeaderControls();
        _hintTimer.Tick -= HideHint;
        _hintTimer.Tick += HideHint;
        _hintTimer.Stop();
        _hintTimer.Start();
    }

    void HideHint(object s, EventArgs e) { _hint.Text = ""; _hintTimer.Stop(); }

    // ───────────── التنقل ─────────────

    static bool IsStorySection(string s) => s is Database.Battles or Database.Prophets or Database.Seerah or Database.Companion or Database.Kids;

    /// <summary>قصص الأطفال بخط أكبر بنحو الثلث</summary>
    double ReaderScaleFor(string section) => section == Database.Kids ? Math.Min(1.8, Settings.ReaderScale * 1.3) : Settings.ReaderScale;

    /// <summary>key قد يكون «adhkar:morning» لفتح تبويب محدد</summary>
    public void ShowSection(string key)
    {
        if (key.StartsWith("adhkar:")) { _tab = key[7..]; key = Database.Adhkar; }
        // «story:prophets:3» من تذكير خطة القراءة
        var parts = key.Split(':');
        if (parts.Length == 3 && parts[0] == "story" && int.TryParse(parts[2], out int sOrd) && IsStorySection(parts[1]))
        {
            OpenAt(parts[1], sOrd, null, resume: true);
            return;
        }
        LeaveStory();
        _search.Text = "";
        _favOnly = false;
        _section = key;
        _stories = IsStorySection(key) ? Database.GetStories(key) : new List<StoryRow>();
        LoadItems();
        RefreshStyles();
    }

    /// <summary>إعادة العرض الحالي بعد تغيير إعداد (التشكيل، الخط، المفضلة…) دون فقدان المكان</summary>
    public void Reload()
    {
        AdaptSidebar();   // إظهار/إخفاء قسم الأطفال فوراً
        _tasbih.Restyle();
        if (_story != null)
        {
            _reader.RefreshTools(Settings.FavoritesEnabled, Settings.FontButtons);
            _reader.BookmarksOn = Settings.BookmarksEnabled;
            _reader.ApplyScale(ReaderScaleFor(_story.Section));
            _reader.Restyle();
            return;
        }
        LoadItems(keepScroll: true);
    }

    /// <summary>ينتقل إلى قسم القصة ثم يفتحها (من البحث أو المفضلة أو التذكير)</summary>
    void OpenAt(string section, int ord, StoryReader.ReadFocus focus, bool resume = false)
    {
        ShowSection(section);
        OpenStory(ord, resume || focus == null, focus);
    }

    StoryReader.ReadFocus _pendingFocus;

    void OpenStory(int ord, bool resume, StoryReader.ReadFocus focus = null)
    {
        LeaveStory();
        _pendingFocus = focus;
        _story = _stories.FirstOrDefault(s => s.Ord == ord);
        if (_story == null) return;
        // بطاقة النبي ﷺ في قصص الأنبياء تفتح قسم السيرة النبوية كاملاً
        if (_story.Section == Database.Prophets && _story.Title == "محمد") { _story = null; ShowSection(Database.Seerah); return; }
        if (Settings.IsTracked(_section)) Database.SetLastOrd(_section, ord);
        Database.SetSetting("last_story", _section + ":" + ord);
        double start = resume && Settings.IsTracked(_section) ? Database.GetReading(_section, ord).Pos : 0;
        if (start >= 0.98) start = 0;   // قصة مكتملة تُفتح من بدايتها
        LoadItems(startPos: start);
        _reader.Focus();
    }

    /// <summary>حفظ موضع القراءة قبل مغادرة القصة</summary>
    void LeaveStory()
    {
        if (_story != null) _reader.FlushPosition();
        if (_focus) SetFocusMode(false);
        _story = null;
        _reader.Clear();
    }

    void CloseStory()
    {
        LeaveStory();
        LoadItems();
    }

    void Step(int dir)
    {
        if (_story == null) return;
        int i = _stories.FindIndex(s => s.Ord == _story.Ord) + dir;
        if (i < 0 || i >= _stories.Count) return;
        OpenStory(_stories[i].Ord, resume: false);
    }

    static string IndexCaption(StoryRow s) => s.Section is Database.Prophets or Database.Kids ? (s.Title == "محمد" ? "صلى الله عليه وسلم" : "عليه السلام") : "";

    void LoadItems(bool keepScroll = false, double startPos = 0)
    {
        bool searching = _search.Text.Trim().Length >= 2;
        bool home = _section == Home && !searching;
        bool tasbih = _section == Tasbih && !searching;
        bool story = IsStorySection(_section) && !searching;
        bool reading = story && _story != null;
        bool index = story && _story == null;
        bool showTabs = _section == Database.Adhkar && !searching;
        bool showSub = showTabs && _tab == "dua";

        _home.Visible = home;
        _tasbih.Visible = tasbih;
        _grid.Visible = index;
        _reader.Visible = reading;
        _view.Visible = !home && !tasbih && !index && !reading;
        _back.Visible = reading;
        int last = index && Settings.IsTracked(_section) ? Database.LastOrd(_section) : -1;
        _continue.Visible = index && last >= 0;
        _favFilter.Visible = index && Settings.FavoritesEnabled;
        _favFilter.Text = _favOnly ? "★ كل القصص" : "☆ المفضلة فقط";
        PlaceHeaderControls();
        _tabs.Visible = showTabs;
        _subTabs.Visible = showSub;
        int chipH = _tabButtons[0].Height + 12;
        if (showSub) BuildSubTabs();
        _header.Height = _title.Height + (showTabs ? chipH : 0) + (showSub ? _subTabs.Height : 0) + 8;
        PlaceHeaderControls();

        _title.Text = searching ? "نتائج البحث" : Sections.First(s => s.Key == _section).Text;

        if (home) { _home.SetSections(BuildHome()); return; }
        if (tasbih) { _tasbih.Focus(); return; }

        if (reading)
        {
            int i = _stories.FindIndex(s => s.Ord == _story.Ord);
            _title.Text = _story.Title;
            _reader.RefreshTools(Settings.FavoritesEnabled, Settings.FontButtons);
            _reader.ApplyScale(ReaderScaleFor(_story.Section));
            _reader.BookmarksOn = Settings.BookmarksEnabled;
            var focus = _pendingFocus;
            _pendingFocus = null;
            _reader.SetStory(_story, Database.GetBody(_story.Section, _story.Ord),
                i > 0 ? _stories[i - 1].Title : null,
                i < _stories.Count - 1 ? _stories[i + 1].Title : null,
                Settings.FavoritesEnabled && Database.IsFav(_story.Section, _story.Ord), startPos,
                focus, Settings.BookmarksEnabled ? Database.Bookmarks(_story.Section, _story.Ord) : null);
            return;
        }

        if (index)
        {
            bool track = Settings.IsTracked(_section);
            var read = track && Settings.ShowReadBadge ? Database.ReadSet(_section) : new HashSet<int>();
            var pct = track ? Database.CompletionMap(_section) : new Dictionary<int, double>();
            var minutes = Settings.ShowReadingTime ? Database.ReadingMinutes(_section) : new Dictionary<int, int>();
            bool favOn = Settings.FavoritesEnabled;
            var favs = favOn ? Database.FavSet(_section) : new HashSet<int>();
            var list = _stories.Where(s => !(favOn && _favOnly) || favs.Contains(s.Ord))
                .Select(s => new IndexItem(s.Ord, s.Grp, s.Title, IndexCaption(s), s.Subtitle,
                    read.Contains(s.Ord), s.Ord == last, favs.Contains(s.Ord),
                    minutes.GetValueOrDefault(s.Ord), read.Contains(s.Ord) ? 1 : pct.GetValueOrDefault(s.Ord))).ToList();
            _grid.EmptyText = _favOnly && favOn ? "لم تضف أي قصة إلى المفضلة بعد" : "";
            _grid.SetItems(list, favOn && _favOnly ? -1 : last);
            return;
        }

        var favItems = Settings.FavoritesEnabled ? Database.FavSet("item") : new HashSet<int>();
        if (searching)
        {
            var results = Database.Search(_search.Text);
            _view.EmptyText = "لا توجد نتائج. البحث يتجاهل التشكيل والهمزات، جرّب كلمة أقصر.";
            _view.SetItems(results.Select(r => r with { Title = SectionName(r.Category) + " ‹ " + r.Title }), favItems);
            return;
        }

        if (_section == Favorites)
        {
            _view.EmptyText = "لا شيء في المفضلة بعد.\nاضغط بزر الفأرة الأيمن على أي ذكر أو دعاء ← «إضافة إلى المفضلة»،\nوللقصص زر ☆ في صفحة القراءة، وللفقرات: زر الفأرة الأيمن ← «ضع علامة».";
            var stories = Settings.StorySections.SelectMany(sec => Database.FavSet(sec).Select(o => (sec, o)))
                .Select(x => Database.GetStories(x.sec).FirstOrDefault(s => s.Ord == x.o)).Where(s => s != null)
                .Select(s => new Item(-s.Ord, s.Section, SectionName(s.Section) + " ‹ " + s.Title, s.Subtitle, "اضغط لفتح القصة ←"));
            var marks = Settings.BookmarksEnabled
                ? Database.Bookmarks().Select(b => new Item(b.Id, ContentView.BookmarkCategory, "🔖 " + SectionName(b.Section) + " ‹ " + b.StoryTitle,
                    b.Snippet + (b.Snippet.Length >= 160 ? "…" : ""), "اضغط للانتقال إلى هذه الفقرة ←"))
                : Enumerable.Empty<Item>();
            _view.SetItems(marks.Concat(Database.FavItems()).Concat(stories), favItems, keepScroll);
            return;
        }

        _view.EmptyText = "لا توجد نتائج";
        _view.SetItems(_tab == "dua" ? Database.GetDuas(_duaCat) : Database.GetItems(Database.Adhkar, _tab), favItems, keepScroll);
    }

    // ───────────── الصفحة الرئيسية ─────────────

    static string Duration(TimeSpan left) => left.TotalMinutes < 60
        ? $"{ArabicText.Num(Math.Max(1, (int)Math.Ceiling(left.TotalMinutes)))} دقيقة"
        : $"{ArabicText.Num((int)left.TotalHours)} ساعة و{ArabicText.Num(left.Minutes)} دقيقة";

    /// <summary>بطاقة رمضان: اليوم من الشهر، والعدّ التنازلي للإفطار (نهاراً) أو للإمساك (ليلاً)</summary>
    HomeView.Section RamadanCard(DateTime today)
    {
        int day = Hijri.Parts(today, Settings.HijriAdjust).Day;
        string title = $"رمضان كريم 🌙  اليوم {ArabicText.Num(day)} من رمضان";
        if (!Settings.PrayerEnabled)
            return new(title, "لعرض موعدي الإفطار والسحور فعّل مواقيت الصلاة", null, new HomeView.Link("فتح الإعدادات…", () => _openSettings?.Invoke()));
        var now = DateTime.Now;
        var t = PrayerTimes.ForSettings(today);
        string body, note;
        if (now < t[0]) { body = $"الإمساك (الفجر) بعد {Duration(t[0] - now)}"; note = $"الإمساك {t[0]:HH:mm}   ·   الإفطار {t[4]:HH:mm}"; }
        else if (now < t[4]) { body = $"الإفطار بعد {Duration(t[4] - now)}"; note = $"المغرب {t[4]:HH:mm}   ·   «لِلصَّائِمِ فَرْحَتَانِ: فَرْحَةٌ عِنْدَ فِطْرِهِ، وَفَرْحَةٌ عِنْدَ لِقَاءِ رَبِّهِ» (متفق عليه)"; }
        else
        {
            var fajr = PrayerTimes.ForSettings(today.AddDays(1))[0];
            body = Hijri.IsRamadan(today.AddDays(1), Settings.HijriAdjust) ? $"الإمساك بعد {Duration(fajr - now)}" : "تقبّل الله صيامكم وقيامكم";
            note = $"الإمساك غداً {fajr:HH:mm}   ·   العشاء {t[5]:HH:mm}";
        }
        return new(title, body, note, null, Big: true);
    }

    /// <summary>بطاقة خطة القراءة: القصة التالية، والإنجاز، ومدى الالتزام بالموعد</summary>
    HomeView.Section PlanCard()
    {
        var st = ReadingPlan.Get();
        string every = Settings.PlanEveryDays switch { 1 => "قصة كل يوم", 7 => "قصة كل أسبوع", var n => $"قصة كل {ArabicText.Num(n)} أيام" };
        string progress = $"أنجزت {ArabicText.Num(st.Done)} من {ArabicText.Num(st.Total)}  ·  {every}  ·  {ReadingPlan.PaceText(st)}";
        if (!Settings.TrackRead) progress += "\nتنبيه: فعّل «حفظ موضع القراءة» من الإعدادات حتى تُحسب القصص المقروءة";
        if (st.Next == null) return new("خطة القراءة", "أتممت الخطة 🎉", progress, new HomeView.Link("ابدأ خطة جديدة…", () => _openSettings?.Invoke()));
        var next = st.Next;
        int pct = (int)Math.Round(Database.GetReading(next.Section, next.Ord).MaxPct * 100);
        int daysLeft = (int)(st.NextDue - DateTime.Today).TotalDays;
        string due = daysLeft > 0 ? $"المتبقي {ArabicText.Num(daysLeft)} {(daysLeft <= 10 ? "أيام" : "يوماً")}" : "موعدها اليوم أو فات";
        return new("خطة القراءة", $"التالي: {SectionName(next.Section)} ‹ {next.Title}",
            (pct > 0 ? $"قرأت منها {ArabicText.Num(pct)}٪  ·  " : "") + due + "\n" + progress,
            new HomeView.Link(pct > 0 ? "أكمل القراءة ←" : "ابدأ القراءة ←", () => OpenAt(next.Section, next.Ord, null, resume: true)));
    }

    /// <summary>بطاقة ورد القرآن: صفحات اليوم، وموضعك في الختمة، والأيام المتتالية</summary>
    HomeView.Section QuranCard()
    {
        // العدد مع المعدود: صفحة، صفحتان، ٣–١٠ صفحات، ١١+ صفحة
        static string Pages(int n) => n switch { 1 => "صفحة واحدة", 2 => "صفحتان", <= 10 => ArabicText.Num(n) + " صفحات", _ => ArabicText.Num(n) + " صفحة" };
        static string Days(int n) => n switch { 1 => "يوم واحد", 2 => "يومين", <= 10 => ArabicText.Num(n) + " أيام", _ => ArabicText.Num(n) + " يوماً" };
        var hist = Database.QuranHistory(366);
        int today = hist[^1], goal = Settings.QuranPages, total = Database.QuranTotal();
        int page = total % Database.MushafPages, khatmat = total / Database.MushafPages, streak = Database.Streak(hist, goal);
        int daysLeft = (int)Math.Ceiling((Database.MushafPages - page) / (double)goal);
        string note = $"الختمة: وصلت إلى الصفحة {ArabicText.Num(page)} من {ArabicText.Num(Database.MushafPages)}  ·  تتمّها بعد نحو {Days(daysLeft)} بهذا الورد"
            + (khatmat > 0 ? $"\nأتممت {ArabicText.Num(khatmat)} ختمة 🎉" : "")
            + (streak > 1 ? $"\n🔥 أتممت وردك {Days(streak)} متتالية" : "");
        string body = today >= goal ? $"أتممت ورد اليوم ✓ ({Pages(today)})" : $"اليوم: {ArabicText.Num(today)} من {Pages(goal)}";
        return new("ورد القرآن 📖", body, note,
            new HomeView.Link(today >= goal ? $"قرأت {Pages(goal)} أخرى +" : $"قرأت ورد اليوم ({Pages(goal - today)}) ✓",
                () => { Database.AddQuranPages(today >= goal ? goal : goal - today); LoadItems(); }));
    }

    /// <summary>بطاقة الجمعة: سورة الكهف (مع علامة «قرأتها اليوم») والصلاة على النبي ﷺ</summary>
    HomeView.Section FridayCard(DateTime today)
    {
        string key = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        bool done = Database.GetSetting("kahf_done") == key;
        const string virtue = "«مَنْ قَرَأَ سُورَةَ الْكَهْفِ يَوْمَ الْجُمُعَةِ أَضَاءَ لَهُ مِنَ النُّورِ مَا بَيْنَ الْجُمُعَتَيْنِ» (صحيح الجامع 6470)\nوأكثِر من الصلاة على النبي ﷺ، وتحرَّ ساعة الإجابة آخر ساعة بعد العصر.";
        return done
            ? new("يوم الجمعة 🕌", "قرأتَ سورة الكهف اليوم ✓ تقبّل الله", virtue, null)
            : new("يوم الجمعة 🕌", "هل قرأتَ سورة الكهف اليوم؟", virtue,
                new HomeView.Link("قرأتُها ✓", () => { Database.SetSetting("kahf_done", key); LoadItems(); }));
    }

    List<HomeView.Section> BuildHome()
    {
        var list = new List<HomeView.Section>();
        var today = DateTime.Today;
        string greg = $"{ArabicText.Num(today.Day)} / {ArabicText.Num(today.Month)} / {ArabicText.Num(today.Year)}";

        if (Settings.PrayerEnabled)
        {
            try
            {
                var t = PrayerTimes.ForSettings(today);
                var (name, at) = PrayerTimes.Next(DateTime.Now);
                var left = at - DateTime.Now;
                string leftText = left.TotalMinutes < 60 ? $"{ArabicText.Num((int)Math.Ceiling(left.TotalMinutes))} دقيقة"
                                                         : $"{ArabicText.Num((int)left.TotalHours)} ساعة و{ArabicText.Num(left.Minutes)} دقيقة";
                string times = string.Join("   ·   ", PrayerTimes.Names.Select((n, i) => $"{n} {t[i]:HH:mm}"));
                var (qLat, qLon) = PrayerTimes.Location();
                double qibla = PrayerTimes.Qibla(qLat, qLon);
                list.Add(new("اليوم", Hijri.Today, $"{greg}م\nالصلاة القادمة: {name} بعد {leftText}\n{times}\nاتجاه القبلة: {ArabicText.Num((int)Math.Round(qibla))}° من الشمال (نحو {PrayerTimes.DirectionName(qibla)})", null, Big: true));
            }
            catch (Exception ex) { Log.Error("Home prayer", ex); }
        }
        if (list.Count == 0)
            list.Add(new("اليوم", Hijri.Today, greg + "م", new HomeView.Link("تفعيل مواقيت الصلاة…", () => _openSettings?.Invoke()), Big: true));

        if (Settings.RamadanMode && Hijri.IsRamadan(today, Settings.HijriAdjust))
        {
            try { list.Add(RamadanCard(today)); } catch (Exception ex) { Log.Error("Home ramadan", ex); }
        }
        if (Settings.PlanEnabled)
        {
            try { list.Add(PlanCard()); } catch (Exception ex) { Log.Error("Home plan", ex); }
        }

        if (Settings.QuranWird)
        {
            try { list.Add(QuranCard()); } catch (Exception ex) { Log.Error("Home quran", ex); }
        }
        if (today.DayOfWeek == DayOfWeek.Friday) list.Add(FridayCard(today));
        if (Settings.HijriEventsOn)
            foreach (var ev in HijriEvents.For(today, Settings.HijriAdjust))
                list.Add(new("مناسبة اليوم 🌙", ev.Text, ev.Source, null));

        // ذكر اليوم: ثابت طوال اليوم (يتغير بتغير التاريخ)
        var adhkar = Database.GetItems(Database.Adhkar).Where(i => i.Body.Length < 420).ToList();
        if (adhkar.Count > 0)
        {
            var d = adhkar[today.DayOfYear % adhkar.Count];
            list.Add(new("ذكر اليوم", ArabicText.Display(d.Body), ArabicText.Display(d.Source), null));
        }

        // أكمل القراءة
        var last = (Database.GetSetting("last_story") ?? "").Split(':');
        if (last.Length == 2 && int.TryParse(last[1], out int lastOrd) && IsStorySection(last[0]))
        {
            var s = Database.GetStories(last[0]).FirstOrDefault(x => x.Ord == lastOrd);
            if (s != null)
            {
                int pct = (int)Math.Round(Database.GetReading(s.Section, s.Ord).MaxPct * 100);
                int readStreak = Database.ReadingStreak();
                string note = (pct > 0 ? $"قرأت {ArabicText.Num(pct)}٪ منها" : "") +
                              (readStreak >= 2 ? (pct > 0 ? "  ·  " : "") + $"🔥 تقرأ منذ {ArabicText.Num(readStreak)} {(readStreak <= 10 ? "أيام" : "يوماً")} متتالية" : "");
                list.Add(new("أكمل من حيث توقفت", $"{SectionName(s.Section)} ‹ {s.Title}", note.Length > 0 ? note : null,
                    new HomeView.Link("متابعة القراءة ←", () => { ShowSection(s.Section); OpenStory(s.Ord, resume: true); })));
            }
        }

        // قصة اليوم: تتناوب بين الأنبياء والسيرة
        string sec = today.DayOfYear % 2 == 0 ? Database.Prophets : Database.Seerah;
        var all = Database.GetStories(sec);
        if (all.Count > 0)
        {
            var s = all[today.DayOfYear / 2 % all.Count];
            int min = Database.ReadingMinutes(sec).GetValueOrDefault(s.Ord);
            list.Add(new("قصة اليوم", $"{SectionName(sec)} ‹ {s.Title}",
                (string.IsNullOrEmpty(s.Subtitle) ? "" : s.Subtitle) + (min > 0 && Settings.ShowReadingTime ? $"  ·  ⏱ نحو {ArabicText.Num(min)} دقيقة" : ""),
                new HomeView.Link("اقرأ القصة ←", () => { ShowSection(sec); OpenStory(s.Ord, resume: true); })));
        }

        int goal = int.TryParse(Database.GetSetting("tasbih_goal"), out var g) && g > 0 ? g : 100;
        int todayCount = Database.TasbihHistory(1)[0];
        int streak = Database.TasbihStreak(goal);
        list.Add(new("السبحة", $"اليوم {ArabicText.Num(todayCount)} من {ArabicText.Num(goal)}" + (todayCount >= goal ? " ✓" : ""),
            streak > 0 ? $"سلسلة متصلة: {ArabicText.Num(streak)} يوم" : "اجعل لك ورداً يومياً ولو قليلاً، «أَحَبُّ الأَعْمَالِ إِلَى اللَّهِ أَدْوَمُهَا وَإِنْ قَلَّ» (متفق عليه)",
            new HomeView.Link("افتح السبحة ←", () => ShowSection(Tasbih))));
        return list;
    }

    void ToggleCurrentFav()
    {
        if (_story == null) return;
        bool now = !Database.IsFav(_story.Section, _story.Ord);
        Database.SetFav(_story.Section, _story.Ord, now);
        FlashHint(now ? "أُضيفت إلى المفضلة ★" : "أُزيلت من المفضلة");
    }

    /// <summary>قائمة النقر اليمين على بطاقة في الفهرس: مقروء / مفضلة</summary>
    void ShowItemMenu(IndexItem it, Point screenPt)
    {
        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = Theme.Font(10.5f), Renderer = new ThemedMenuRenderer(), BackColor = Theme.Card };
        if (Settings.IsTracked(_section))
        {
            bool isRead = Database.ReadSet(_section).Contains(it.Ord);
            menu.Items.Add(new ToolStripMenuItem(isRead ? "إلغاء علامة «مقروء»" : "تعليم كمقروء", null, (_, _) =>
            {
                if (isRead) Database.Unmark(_section, it.Ord); else Database.MarkRead(_section, it.Ord);
                LoadItems(keepScroll: true);
            }) { ForeColor = Theme.Text });
        }
        if (Settings.FavoritesEnabled)
        {
            bool fav = Database.IsFav(_section, it.Ord);
            menu.Items.Add(new ToolStripMenuItem(fav ? "إزالة من المفضلة" : "إضافة إلى المفضلة ★", null, (_, _) =>
            {
                Database.SetFav(_section, it.Ord, !fav);
                LoadItems(keepScroll: true);
            }) { ForeColor = Theme.Text });
        }
        if (menu.Items.Count == 0) { menu.Dispose(); return; }
        menu.Closed += (_, _) => BeginInvoke(new Action(() => { var f = menu.Font; menu.Dispose(); f.Dispose(); }));   // الخط أُنشئ لهذه القائمة وحدها
        menu.Show(screenPt);
    }

    void BuildSubTabs()
    {
        if (_subButtons.Count == 0)
        {
            var all = MakeChip("الكل", null, () => { _duaCat = null; LoadItems(); RefreshStyles(); });
            _subTabs.Controls.Add(all);
            _subButtons.Add(all);
            foreach (var cat in Database.DuaCategories())
            {
                var b = MakeChip(cat, cat, () => { _duaCat = cat; LoadItems(); RefreshStyles(); });
                _subTabs.Controls.Add(b);
                _subButtons.Add(b);
            }
        }
        // الارتفاع حسب عدد الصفوف الفعلي (لا رقم ثابت)
        int w = Math.Max(200, _header.Width - 32), x = 0, rows = 1, h = _subButtons[0].Height + 6;
        foreach (var b in _subButtons) { int bw = b.Width + 8; if (x + bw > w) { rows++; x = 0; } x += bw; }
        _subTabs.Height = rows * h + 8;
        RefreshStyles();
    }

    static string SectionName(string cat) => Sections.FirstOrDefault(x => x.Key == cat).Text ?? "الأذكار والأدعية";

    void RefreshStyles()
    {
        foreach (var b in _nav) b.Selected = (string)b.Tag == _section;
        foreach (var b in _tabButtons) b.Selected = (string)b.Tag == _tab;
        foreach (var b in _subButtons) b.Selected = (string)b.Tag == _duaCat;
    }

    /// <summary>حجم النافذة وموضعها كما تُركا (إن كانا ما زالا داخل شاشة موجودة)</summary>
    void LoadBounds()
    {
        var p = (Database.GetSetting("window") ?? "").Split(',');
        if (p.Length != 5 || !p.Take(4).All(x => int.TryParse(x, out _))) return;
        var r = new Rectangle(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]));
        if (r.Width < MinimumSize.Width || r.Height < MinimumSize.Height) return;
        if (!Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(r))) return;   // شاشة فُصلت: نعود للمنتصف
        StartPosition = FormStartPosition.Manual;
        Bounds = r;
        if (p[4] == "1") WindowState = FormWindowState.Maximized;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        var b = WindowState == FormWindowState.Normal ? Bounds : base.RestoreBounds;
        if (WindowState != FormWindowState.Minimized || b.Width > 0)
            Database.SetSetting("window", $"{b.X},{b.Y},{b.Width},{b.Height},{(WindowState == FormWindowState.Maximized ? 1 : 0)}");
        if (_story != null) _reader.FlushPosition();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _hintTimer.Dispose(); _searchTimer.Dispose(); }
        base.Dispose(disposing);
    }
}

/// <summary>عنوان الصفحة: يُرسم نصه يمين الأزرار فقط، ويُختصر بـ «…» إن ضاقت المساحة.
/// (تغيير Padding أثناء التخطيط يوقف الإرساء أو يدخل في حلقة، فالرسم هنا لا يغيّر أي تخطيط)</summary>
class TitleLabel : Label
{
    /// <summary>عرض الأزرار ومربع البحث من يسار الشاشة</summary>
    public int Reserve;

    protected override void OnPaint(PaintEventArgs e)
    {
        var r = new Rectangle(Reserve, 0, Math.Max(0, Width - Reserve - 22), Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, r, ForeColor,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
