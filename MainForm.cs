namespace GundiBatout;

public class MainForm : Form
{
    public bool ExitRequested;

    readonly Action _openSettings;
    readonly ContentView _view = new() { Dock = DockStyle.Fill };
    readonly StoryGrid _grid = new() { Dock = DockStyle.Fill, Visible = false };
    readonly StoryReader _reader = new() { Dock = DockStyle.Fill, Visible = false };
    readonly TasbihPanel _tasbih = new() { Dock = DockStyle.Fill, Visible = false };
    readonly Panel _header = new() { Dock = DockStyle.Top, Height = 64 };
    readonly Panel _sidebar = new() { Dock = DockStyle.Right, Width = 220 };
    readonly Label _title = new();
    readonly TextBox _search = new();
    readonly Label _hint = new();
    readonly Button _back = new();
    readonly Button _favFilter = new();
    bool _favOnly;
    readonly FlowLayoutPanel _tabs = new();
    readonly FlowLayoutPanel _subTabs = new();
    readonly List<Button> _nav = new();
    readonly List<Button> _tabButtons = new();
    readonly List<Button> _subButtons = new();
    readonly List<Control> _sidebarItems = new();

    static readonly (string Text, string Key)[] Sections =
    {
        ("الأذكار (الورد اليومي)", Database.Adhkar),
        ("البطولات الإسلامية", Database.Battles),
        ("قصص الأنبياء", Database.Prophets),
        ("السيرة النبوية", Database.Seerah),
        ("رفيق الميدان", Database.Companion),
        ("السبحة", "tasbih"),
    };

    static readonly (string Text, string Key)[] AdhkarTabs =
    {
        ("الصباح", "morning"),
        ("المساء", "evening"),
        ("بعد الصلاة", "prayer"),
        ("النوم", "sleep"),
        ("الاستيقاظ", "wake"),
        ("أدعية مختارة", "dua"),
    };

    string _section = Database.Adhkar;
    string _tab = "morning";
    string _duaCat;                 // null = كل الأدعية
    List<StoryRow> _stories = new(); // قصص القسم الحالي
    StoryRow _story;                 // القصة المفتوحة

    public MainForm(Action openSettings)
    {
        _openSettings = openSettings;

        Text = "ثغر";
        Icon = Theme.MakeIcon();
        Size = new Size(1100, 720);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Font(11f);
        DoubleBuffered = true;

        BuildSidebar();
        BuildHeader();

        // ترتيب الإضافة مهم في الـ Docking: المحتوى أولاً ثم الحواف
        Controls.Add(_reader);
        Controls.Add(_grid);
        Controls.Add(_tasbih);
        Controls.Add(_view);
        Controls.Add(_header);
        Controls.Add(_sidebar);

        int h = DateTime.Now.Hour;
        _tab = h < 12 ? "morning" : h < 21 ? "evening" : "sleep";

        _view.Copied += () => FlashHint("تم النسخ ✓");
        _grid.Selected += it => OpenStory(it.Ord);
        _reader.Prev += () => Step(-1);
        _reader.Next += () => Step(+1);
        _reader.Index += CloseStory;
        _reader.FavToggled += ToggleCurrentFav;
        _reader.ScaleChanged += sc => Settings.SaveReaderScale(sc);
        _grid.ContextRequested += ShowItemMenu;
        _reader.ReachedEnd += () =>
        {
            if (_story == null || !Settings.IsTracked(_story.Section)) return;
            Database.MarkRead(_story.Section, _story.Ord);
        };

        Resize += (_, _) => AdaptSidebar();
        ShowSection(Database.Adhkar);
        AdaptSidebar();
    }

    // ───────────── الشريط الجانبي (يتكيف مع عرض النافذة) ─────────────

    void BuildSidebar()
    {
        _sidebar.BackColor = Theme.Sidebar;

        var logo = new Label
        {
            Text = "ثغر",
            Font = Theme.Font(20f, FontStyle.Bold),
            ForeColor = Theme.Gold,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 24),
            Size = new Size(_sidebar.Width, 50),
        };
        var sub = new Label
        {
            Text = "اذكر ربك وكن على ثغرك",
            Font = Theme.Font(10f),
            ForeColor = Theme.SubText,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 74),
            Size = new Size(_sidebar.Width, 26),
        };
        _sidebar.Controls.Add(logo);
        _sidebar.Controls.Add(sub);
        _sidebarItems.Add(logo);
        _sidebarItems.Add(sub);

        int y = 130;
        foreach (var (text, key) in Sections)
        {
            var b = MakeNavButton(text);
            b.Location = new Point(0, y);
            b.Tag = key;
            b.Click += (_, _) => ShowSection(key);
            _sidebar.Controls.Add(b);
            _nav.Add(b);
            _sidebarItems.Add(b);
            y += 56;
        }

        var settings = MakeNavButton("الإعدادات");
        settings.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        settings.Location = new Point(0, _sidebar.Height - 70);
        settings.Click += (_, _) => _openSettings?.Invoke();
        _sidebar.Controls.Add(settings);
        _sidebarItems.Add(settings);
    }

    /// <summary>عرض الشريط الجانبي نحو خُمس النافذة بين ١٧٠ و٢٤٠ بكسل</summary>
    void AdaptSidebar()
    {
        int w = Math.Clamp(ClientSize.Width / 5, 170, 240);
        if (_sidebar.Width == w) return;
        _sidebar.Width = w;
        foreach (var c in _sidebarItems) c.Width = w;
    }

    Button MakeNavButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Size = new Size(_sidebar.Width, 52),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 0, 22, 0),
            Font = Theme.Font(12.5f, FontStyle.Bold),
            ForeColor = Theme.Text,
            BackColor = Theme.Sidebar,
            Cursor = Cursors.Hand,
            RightToLeft = RightToLeft.Yes,
            TabStop = false,
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.CardHover;
        return b;
    }

    // ───────────── الترويسة ─────────────

    Button MakeChip(string text, object tag, EventHandler click)
    {
        var tb = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.Font(11f, FontStyle.Bold),
            Padding = new Padding(8, 2, 8, 2),
            Margin = new Padding(6, 0, 6, 0),
            Cursor = Cursors.Hand,
            Tag = tag,
            TabStop = false,
        };
        tb.FlatAppearance.BorderSize = 0;
        tb.Click += click;
        return tb;
    }

    void BuildHeader()
    {
        _header.BackColor = Theme.Bg;
        _title.Font = Theme.Font(22f, FontStyle.Bold);
        _title.ForeColor = Theme.Text;
        _title.AutoSize = false;
        _title.AutoEllipsis = true;
        _title.TextAlign = ContentAlignment.MiddleLeft;   // في الواجهة العربية MiddleLeft = يمين الشاشة
        _title.Dock = DockStyle.Top;
        _title.Height = 52;
        _title.Padding = new Padding(0, 0, 22, 0);

        _tabs.Dock = DockStyle.Fill;
        _tabs.RightToLeft = RightToLeft.Yes;
        _tabs.FlowDirection = FlowDirection.LeftToRight;   // مع RTL يبدأ من اليمين
        _tabs.Padding = new Padding(16, 2, 16, 0);
        _tabs.WrapContents = false;
        _tabs.AutoScroll = false;

        foreach (var (text, key) in AdhkarTabs)
        {
            var tb = MakeChip(text, key, (s, _) => { _tab = (string)((Button)s).Tag; LoadItems(); RefreshStyles(); });
            _tabs.Controls.Add(tb);
            _tabButtons.Add(tb);
        }

        _subTabs.Dock = DockStyle.Bottom;
        _subTabs.Height = 88;
        _subTabs.RightToLeft = RightToLeft.Yes;
        _subTabs.FlowDirection = FlowDirection.LeftToRight;
        _subTabs.Padding = new Padding(16, 2, 16, 0);
        _subTabs.WrapContents = true;
        _subTabs.AutoScroll = false;
        _subTabs.Visible = false;

        _search.Font = Theme.Font(11f);
        _search.Width = 230;
        _search.Location = new Point(20, 10);
        _search.BackColor = Theme.Card;
        _search.ForeColor = Theme.Text;
        _search.BorderStyle = BorderStyle.FixedSingle;
        _search.RightToLeft = RightToLeft.Yes;
        _search.PlaceholderText = "ابحث في كل الأقسام...";
        _search.TextChanged += (_, _) => LoadItems();

        _hint.AutoSize = true;
        _hint.Font = Theme.Font(10f);
        _hint.ForeColor = Theme.Gold;
        _hint.Location = new Point(500, 16);

        _back.Text = "→ الفهرس";
        _back.Font = Theme.Font(10.5f, FontStyle.Bold);
        _back.FlatStyle = FlatStyle.Flat;
        _back.FlatAppearance.BorderSize = 0;
        _back.BackColor = Theme.Gold;
        _back.ForeColor = Color.FromArgb(13, 22, 38);
        _back.Cursor = Cursors.Hand;
        _back.RightToLeft = RightToLeft.Yes;
        _back.Size = new Size(130, 34);
        _back.Location = new Point(270, 11);
        _back.Visible = false;
        _back.TabStop = false;
        _back.Click += (_, _) => CloseStory();

        _favFilter.Font = Theme.Font(10.5f, FontStyle.Bold);
        _favFilter.FlatStyle = FlatStyle.Flat;
        _favFilter.FlatAppearance.BorderSize = 0;
        _favFilter.Cursor = Cursors.Hand;
        _favFilter.RightToLeft = RightToLeft.Yes;
        _favFilter.Size = new Size(150, 34);
        _favFilter.Location = new Point(270, 11);
        _favFilter.Visible = false;
        _favFilter.TabStop = false;
        _favFilter.Click += (_, _) => { _favOnly = !_favOnly; LoadItems(); };
        _title.Controls.Add(_favFilter);

        _title.Controls.Add(_back);
        _title.Controls.Add(_search);
        _title.Controls.Add(_hint);

        _header.Controls.Add(_tabs);
        _header.Controls.Add(_subTabs);
        _header.Controls.Add(_title);
    }

    readonly System.Windows.Forms.Timer _hintTimer = new() { Interval = 1800 };

    void FlashHint(string text)
    {
        _hint.Text = text;
        _hintTimer.Tick -= HideHint;
        _hintTimer.Tick += HideHint;
        _hintTimer.Stop();
        _hintTimer.Start();
    }

    void HideHint(object s, EventArgs e) { _hint.Text = ""; _hintTimer.Stop(); }

    // ───────────── التنقل بين الأقسام والقصص ─────────────

    static bool IsStorySection(string s) => s is Database.Battles or Database.Prophets or Database.Seerah or Database.Companion;

    void ShowSection(string key)
    {
        _search.Text = "";
        _story = null;
        _favOnly = false;
        _section = key;
        _stories = IsStorySection(key) ? Database.GetStories(key) : new List<StoryRow>();
        LoadItems();
        RefreshStyles();
    }

    void OpenStory(int ord)
    {
        _story = _stories.FirstOrDefault(s => s.Ord == ord);
        if (_story == null) return;
        if (Settings.IsTracked(_section)) Database.SetLastOrd(_section, ord);
        LoadItems();
    }

    void CloseStory()
    {
        _story = null;
        LoadItems();
    }

    void Step(int dir)
    {
        int i = _stories.FindIndex(s => s.Ord == _story.Ord) + dir;
        if (i < 0 || i >= _stories.Count) return;
        OpenStory(_stories[i].Ord);
    }

    string IndexCaption(StoryRow s) => s.Section == Database.Prophets ? (s.Title == "محمد" ? "صلى الله عليه وسلم" : "عليه السلام") : "";

    void LoadItems()
    {
        bool searching = _search.Text.Trim().Length >= 2;
        bool tasbih = _section == "tasbih" && !searching;
        bool story = IsStorySection(_section) && !searching;
        bool reading = story && _story != null;
        bool index = story && _story == null;
        bool showTabs = _section == Database.Adhkar && !searching;
        bool showSub = showTabs && _tab == "dua";

        _tasbih.Visible = tasbih;
        _grid.Visible = index;
        _reader.Visible = reading;
        _view.Visible = !tasbih && !index && !reading;
        _back.Visible = reading;
        _favFilter.Visible = index && Settings.FavoritesEnabled;
        _favFilter.Text = _favOnly ? "★ كل القصص" : "☆ المفضلة فقط";
        _favFilter.BackColor = _favOnly ? Theme.Gold : Theme.Card;
        _favFilter.ForeColor = _favOnly ? Color.FromArgb(13, 22, 38) : Theme.Text;
        _tabs.Visible = showTabs;
        _subTabs.Visible = showSub;
        _header.Height = 52 + (showTabs ? 52 : 0) + (showSub ? 88 : 0) + 12;

        _title.Text = searching ? "نتائج البحث" : Sections.First(s => s.Key == _section).Text;

        if (tasbih) return;

        if (reading)
        {
            int i = _stories.FindIndex(s => s.Ord == _story.Ord);
            _title.Text = _story.Title;
            _back.Text = "→ الفهرس";
            _reader.RefreshTools(Settings.FavoritesEnabled, Settings.FontButtons);
            _reader.ApplyScale(Settings.ReaderScale);
            _reader.SetStory(_story,
                i > 0 ? _stories[i - 1].Title : null,
                i < _stories.Count - 1 ? _stories[i + 1].Title : null,
                Settings.FavoritesEnabled && Database.IsFav(_story.Section, _story.Ord));
            return;
        }

        if (index)
        {
            bool track = Settings.IsTracked(_section);
            var read = track && Settings.ShowReadBadge ? Database.ReadSet(_section) : new HashSet<int>();
            int last = track ? Database.LastOrd(_section) : -1;
            bool favOn = Settings.FavoritesEnabled;
            var favs = favOn ? Database.FavSet(_section) : new HashSet<int>();
            var list = _stories.Where(s => !(favOn && _favOnly) || favs.Contains(s.Ord))
                .Select(s => new IndexItem(s.Ord, s.Grp, s.Title, IndexCaption(s), s.Subtitle,
                    read.Contains(s.Ord), s.Ord == last, favs.Contains(s.Ord))).ToList();
            _grid.EmptyText = _favOnly && favOn ? "لم تضف أي قصة إلى المفضلة بعد" : "";
            _grid.SetItems(list, favOn && _favOnly ? -1 : last);
            return;
        }

        if (searching)
        {
            var results = Database.Search(_search.Text);
            _view.SetItems(results.Select(r => r with { Title = SectionName(r.Category) + " ‹ " + r.Title }));
            return;
        }

        if (showSub) BuildSubTabs();

        _view.SetItems(_section != Database.Adhkar ? Database.GetItems(_section)
            : _tab == "dua" ? Database.GetDuas(_duaCat)
            : Database.GetItems(Database.Adhkar, _tab));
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
        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = Theme.Font(10.5f) };
        if (Settings.IsTracked(_section))
        {
            bool isRead = Database.ReadSet(_section).Contains(it.Ord);
            menu.Items.Add(isRead ? "إلغاء علامة «مقروء»" : "تعليم كمقروء", null, (_, _) =>
            {
                if (isRead) Database.Unmark(_section, it.Ord); else Database.MarkRead(_section, it.Ord);
                LoadItems();
            });
        }
        if (Settings.FavoritesEnabled)
        {
            bool fav = Database.IsFav(_section, it.Ord);
            menu.Items.Add(fav ? "إزالة من المفضلة" : "إضافة إلى المفضلة", null, (_, _) =>
            {
                Database.SetFav(_section, it.Ord, !fav);
                LoadItems();
            });
        }
        if (menu.Items.Count == 0) { menu.Dispose(); return; }
        menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
        menu.Show(screenPt);
    }

    void BuildSubTabs()
    {
        if (_subButtons.Count == 0)
        {
            var all = MakeChip("الكل", null, (s, _) => { _duaCat = null; LoadItems(); RefreshStyles(); });
            _subTabs.Controls.Add(all);
            _subButtons.Add(all);
            foreach (var cat in Database.DuaCategories())
            {
                var b = MakeChip(cat, cat, (s, _) => { _duaCat = (string)((Button)s).Tag; LoadItems(); RefreshStyles(); });
                b.Font = Theme.Font(10f, FontStyle.Bold);
                _subTabs.Controls.Add(b);
                _subButtons.Add(b);
            }
        }
        RefreshStyles();
    }

    static string SectionName(string cat) => Sections.FirstOrDefault(x => x.Key == cat).Text ?? "";

    void RefreshStyles()
    {
        foreach (var b in _nav)
        {
            bool on = (string)b.Tag == _section;
            b.BackColor = on ? Theme.Card : Theme.Sidebar;
            b.ForeColor = on ? Theme.Gold : Theme.Text;
        }
        foreach (var b in _tabButtons)
        {
            bool on = (string)b.Tag == _tab;
            b.BackColor = on ? Theme.Gold : Theme.Card;
            b.ForeColor = on ? Color.FromArgb(13, 22, 38) : Theme.Text;
        }
        foreach (var b in _subButtons)
        {
            bool on = (string)b.Tag == _duaCat;
            b.BackColor = on ? Theme.Green.Lighten() : Theme.Card;
            b.ForeColor = on ? Color.FromArgb(13, 22, 38) : Theme.Text;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _hintTimer.Dispose();
        base.Dispose(disposing);
    }
}
