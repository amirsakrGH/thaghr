namespace Thaghr;

/// <summary>
/// الإعدادات: قائمة أقسام يميناً ومحتوى القسم يساراً، بطاقات بصفوف موحّدة (العنوان والوصف يميناً، العنصر يساراً).
/// كل تغيير يُطبَّق ويُحفظ فوراً (لا زر «حفظ»). نافذة غير مقيِّدة: تبقى مفتوحة بجوار النافذة الرئيسية للمعاينة الحية.
/// </summary>
public class SettingsForm : Form
{
    static SettingsForm _open;
    public static Action ShowReminderNow;

    public static void ShowSingle()
    {
        if (_open == null || _open.IsDisposed) { _open = new SettingsForm(); _open.Show(); }
        if (_open.WindowState == FormWindowState.Minimized) _open.WindowState = FormWindowState.Normal;
        _open.Activate();
    }

    static readonly (string Key, string Name)[] Pages =
    {
        ("look", "المظهر"), ("remind", "التذكيرات"), ("prayer", "مواقيت الصلاة"),
        ("read", "القراءة"), ("system", "النظام"), ("about", "حول ثغر"),
    };

    static readonly (string Key, string Name)[] StorySections =
    {
        (Database.Prophets, "قصص الأنبياء"), (Database.Seerah, "السيرة النبوية"),
        (Database.Battles, "البطولات الإسلامية"), (Database.Companion, "رفيق الميدان"),
    };

    readonly Panel _nav = new() { Dock = DockStyle.Right, Width = 210 };
    readonly Panel _content = new() { Dock = DockStyle.Fill, AutoScroll = true };
    readonly FlowLayoutPanel _stack = new() { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
    readonly List<NavItem> _navItems = new();
    string _page = "look";
    Font _font;

    public SettingsForm()
    {
        Text = "الإعدادات — ثغر";
        Icon = Theme.AppIcon;
        StartPosition = FormStartPosition.CenterScreen;
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = false;   // القائمة Dock يمين فعلاً؛ القلب الكامل كان ينقلها لليسار
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(940, 680);
        MinimumSize = new Size(760, 520);
        KeyPreview = true;
        _content.Controls.Add(_stack);
        Controls.Add(_content);
        Controls.Add(_nav);
        _content.Resize += (_, _) => FitWidth();
        BuildAll();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }

    /// <summary>إعادة بناء كاملة (بعد تغيير الثيم أو حجم الخط) مع الحفاظ على القسم الحالي</summary>
    void BuildAll()
    {
        SuspendLayout();
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        var oldFont = _font;   // لا نتخلص من Font مباشرة: أول مرة يكون الخط الافتراضي المشترك لويندوز فورمز
        Font = _font = Theme.Font(10.5f);
        oldFont?.Dispose();
        _nav.BackColor = Theme.Sidebar;
        _content.BackColor = Theme.Bg;
        _stack.BackColor = Theme.Bg;
        foreach (Control c in _nav.Controls.Cast<Control>().ToList()) c.Dispose();
        _navItems.Clear();

        var logo = new LogoBox { Size = new Size(56, 56), Location = new Point((_nav.Width - 56) / 2, 18), TabStop = false };
        _nav.Controls.Add(logo);
        var name = new Label { Text = "الإعدادات", Font = Theme.Font(13f, FontStyle.Bold), ForeColor = Theme.Gold, AutoSize = false,
                               TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(0, 78, _nav.Width, 34), UseMnemonic = false };
        _nav.Controls.Add(name);

        int y = 124;
        foreach (var (key, title) in Pages)
        {
            var item = new NavItem(title) { Bounds = new Rectangle(8, y, _nav.Width - 16, 44), Tag = key, TabIndex = _navItems.Count };
            item.Click += (_, _) => ShowPage(key);
            _nav.Controls.Add(item);
            _navItems.Add(item);
            y += 48;
        }
        var reset = new UiButton("استعادة الإعدادات الافتراضية") { TabIndex = 100 };
        reset.Width = _nav.Width - 24;
        reset.Location = new Point(12, _nav.Height - reset.Height - 16);
        reset.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        reset.Click += (_, _) =>
        {
            if (!Confirm("سيتم إرجاع كل الإعدادات إلى قيمها الأصلية (لن يُمسّ تقدمك في القراءة ولا المفضلة ولا السبحة). متأكد؟")) return;
            Settings.ResetToDefaults();
            QueueRebuild();
        };
        _nav.Controls.Add(reset);
        ShowPage(_page);
        ResumeLayout(true);
    }

    internal void ShowPage(string key)
    {
        _page = key;
        foreach (var n in _navItems) n.Selected = (string)n.Tag == key;
        _stack.SuspendLayout();
        foreach (Control c in _stack.Controls.Cast<Control>().ToList()) c.Dispose();
        _stack.Controls.Clear();
        var title = new Label { Text = Pages.First(p => p.Key == key).Name, Font = Theme.Font(16.5f, FontStyle.Bold), ForeColor = Theme.Text,
                                AutoSize = true, Margin = new Padding(0, 8, 0, 16), UseMnemonic = false };
        _stack.Controls.Add(title);
        switch (key)
        {
            case "look": PageLook(); break;
            case "remind": PageRemind(); break;
            case "prayer": PagePrayer(); break;
            case "read": PageRead(); break;
            case "system": PageSystem(); break;
            case "about": PageAbout(); break;
        }
        FitWidth();
        _stack.ResumeLayout(true);
        _content.AutoScrollPosition = Point.Empty;
    }

    // نحجز عرض شريط التمرير دائماً: يظهر بعد بناء الصفحة فيضيّق المساحة
    int CardWidth => Math.Clamp(_content.ClientSize.Width - 48 - (_content.VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth), 420, 760);

    void FitWidth()
    {
        _stack.Padding = new Padding(24, 16, 24, 24);
        foreach (var c in _stack.Controls.OfType<SettingsCard>()) c.SetWidth(CardWidth);
    }

    SettingsCard Card(string title)
    {
        var c = new SettingsCard(title);
        c.SetWidth(CardWidth);
        _stack.Controls.Add(c);
        return c;
    }

    static void Save() => Settings.Save();

    static Toggle Tog(bool on, Action<bool> set)
    {
        var t = new Toggle(on);
        t.Changed += v => { set(v); Save(); };
        return t;
    }

    static ThemedCombo Combo<T>(IEnumerable<(T Value, string Text)> items, T selected, Action<T> set, int width = 240)
    {
        var c = new ThemedCombo { Width = width };
        var list = items.ToList();
        foreach (var it in list) c.Items.Add(it.Text);
        c.SelectedIndex = Math.Max(0, list.FindIndex(i => Equals(i.Value, selected)));
        c.SelectedIndexChanged += (_, _) => { set(list[c.SelectedIndex].Value); Save(); };
        return c;
    }

    static string Time(int minutes) => $"{minutes / 60:00}:{minutes % 60:00}";
    static IEnumerable<(int, string)> HalfHours() => Enumerable.Range(0, 48).Select(i => (i * 30, Time(i * 30)));

    // ═════════════ المظهر ═════════════
    void PageLook()
    {
        var c = Card("سمة القراءة");
        // الأربعة في صف واحد بمواضع محسوبة (من اليمين)، بعرض يتبع البطاقة
        int cw = Math.Clamp((CardWidth - 60 - 3 * 12) / 4, 110, 170), chh = cw * 4 / 5 + 4;
        var grid = new Panel { Size = new Size(4 * cw + 3 * 12, chh), BackColor = Theme.Card, Anchor = AnchorStyles.Right };
        int i0 = 0;
        foreach (var p in Palette.All)
        {
            var tc = new ThemeCard(p, !Settings.FollowWindows && Settings.ThemeKey == p.Key)
            { Bounds = new Rectangle(grid.Width - (i0 + 1) * cw - i0 * 12, 0, cw, chh), TabIndex = i0++ };
            tc.Click += (_, _) =>
            {
                Settings.ThemeKey = p.Key;
                Settings.FollowWindows = false;
                Save();
                QueueRebuild();
            };
            grid.Controls.Add(tc);
        }
        c.Full(grid);
        c.Row("اتباع سمة ويندوز", "«رَقّ» عندما يكون ويندوز فاتحاً، و«ثغر» عندما يكون داكناً", Tog(Settings.FollowWindows, v => Settings.FollowWindows = v));
        c.Row("سمة ليلية تلقائية", "«ليل» من المغرب إلى الفجر، وسمتك المختارة نهاراً (أوقات المواقيت إن كانت مفعّلة، وإلا ٦ مساءً–٦ صباحاً)",
            Tog(Settings.NightAuto, v => Settings.NightAuto = v));
        // إعادة البناء بعد تبديل «اتباع ويندوز» لأن الألوان قد تتغير
        Settings.Changed -= RebuildIfThemeChanged;
        Settings.Changed += RebuildIfThemeChanged;
        _lastPalette = Theme.P;

        var f = Card("الخط والتباعد");
        var preview = new Label { AutoSize = true, MaximumSize = new Size(CardWidth - 64, 0), Padding = new Padding(16, 12, 16, 12),
                                  BackColor = Theme.Bg, ForeColor = Theme.Text, UseMnemonic = false };
        const string sampleText = "قال رسول الله ﷺ: «كَلِمَتَانِ خَفِيفَتَانِ عَلَى اللِّسَانِ، ثَقِيلَتَانِ فِي الْمِيزَانِ، حَبِيبَتَانِ إِلَى الرَّحْمَنِ: سُبْحَانَ اللَّهِ وَبِحَمْدِهِ، سُبْحَانَ اللَّهِ الْعَظِيمِ» (متفق عليه)";
        Font previewFont = null;   // نتخلص فقط من الخط الذي أنشأناه (Font الموروث من الأب مشترك)
        void UpdatePreview()
        {
            var old = previewFont;
            preview.Font = previewFont = Theme.ReadingFont(13.5f * (float)Settings.ReaderScale);
            preview.Text = ArabicText.Display(sampleText);
            old?.Dispose();
        }
        var ui = new Slider(90, 140, 5, (int)Math.Round(Settings.UiScale * 100), v => ArabicText.Num(v) + "٪");
        ui.Committed += v => { Settings.UiScale = v / 100.0; Save(); QueueRebuild(); };
        f.Row("حجم خط الواجهة", "يكبّر القوائم والأزرار والبطاقات كلها", ui);
        var rs = new Slider(80, 180, 10, (int)Math.Round(Settings.ReaderScale * 100), v => ArabicText.Num(v) + "٪");
        rs.Changed += v => { Settings.ReaderScale = v / 100.0; UpdatePreview(); };
        rs.Committed += v => { Settings.SaveReaderScale(v / 100.0); Save(); };
        f.Row("حجم خط القراءة", "للقصص والسيرة والأذكار؛ يمكن تغييره أيضاً من داخل صفحة القراءة", rs);
        double[] spacing = { 0.9, 1.0, 1.2, 1.4 };
        var sp = new Segments(new[] { "مضغوط", "عادي", "واسع", "واسع جداً" }, Array.FindIndex(spacing, s => Math.Abs(s - Settings.LineSpacing) < 0.01) is var i and >= 0 ? i : 1);
        sp.Changed += v => { Settings.LineSpacing = spacing[v]; Save(); };
        f.Row("تباعد الأسطر", "المسافة بين أسطر النصوص الطويلة", sp);
        f.Row("خط القراءة", "Amiri خط نسخي كلاسيكي مريح للقراءة الطويلة؛ والآيات تُعرض به دائماً",
            Combo(new[] { ("cairo", "Cairo (القاهرة)"), ("amiri", "Amiri (الأميري)") }, Settings.ReadingFont, v => { Settings.ReadingFont = v; UpdatePreview(); }));
        f.Full(preview);
        UpdatePreview();
    }

    Palette _lastPalette;
    Action _qiblaHook;
    void RebuildIfThemeChanged()
    {
        if (IsDisposed || Theme.P == _lastPalette) return;
        _lastPalette = Theme.P;
        QueueRebuild();
    }

    bool _rebuildQueued;
    /// <summary>إعادة البناء بعد انتهاء الحدث الحالي: لا نحذف عنصراً أثناء تنفيذ نقرته، وطلبان متتاليان = بناء واحد</summary>
    void QueueRebuild()
    {
        if (_rebuildQueued || IsDisposed) return;
        _rebuildQueued = true;
        BeginInvoke(new Action(() => { _rebuildQueued = false; if (!IsDisposed) BuildAll(); }));
    }

    // ═════════════ التذكيرات ═════════════
    void PageRemind()
    {
        var c = Card("التذكير الدوري");
        c.Row("تفعيل التذكير", "إشعار هادئ صغير في ركن الشاشة لا يسرق التركيز", Tog(Settings.NotificationsEnabled, v => Settings.NotificationsEnabled = v));
        int[] mins = { 5, 10, 15, 30, 60 };
        int idx = Array.IndexOf(mins, Settings.IntervalMinutes);
        var custom = new NumericUpDown { Minimum = 1, Maximum = 240, Value = Settings.IntervalMinutes, Width = 90, BackColor = Theme.Bg, ForeColor = Theme.Text,
                                         Font = Theme.Font(10.5f), Visible = idx < 0, RightToLeft = RightToLeft.No };
        var seg = new Segments(new[] { "٥ د", "١٠ د", "١٥ د", "٣٠ د", "ساعة", "مخصص" }, idx < 0 ? 5 : idx);
        Control customLabel = null;
        seg.Changed += v =>
        {
            custom.Visible = v == 5;
            customLabel.Visible = v == 5;
            if (v < 5) { Settings.IntervalMinutes = mins[v]; Save(); }
        };
        custom.ValueChanged += (_, _) => { Settings.IntervalMinutes = (int)custom.Value; Save(); };
        c.Row("الفاصل بين التذكيرات", "اختر «مخصص» لكتابة أي عدد من الدقائق (١–٢٤٠)", seg);
        customLabel = c.Row("الفاصل المخصص (بالدقائق)", null, custom);
        customLabel.Visible = custom.Visible;
        foreach (var (key, name, desc) in new[] { ("reminder", "رسائل قصيرة", "عبارات تحفيزية وتذكير بالذكر"), ("adhkar", "أذكار", "من أذكار الصباح والمساء والصلاة والنوم"), ("dua", "أدعية", "من الأدعية المختارة القصيرة") })
            c.Row("تضمين: " + name, desc, Tog(Settings.ReminderCats.Contains(key), v => { if (v) Settings.ReminderCats.Add(key); else Settings.ReminderCats.Remove(key); }));
        c.Row("صوت الإشعار", "صوت ويندوز خفيف عند ظهور التذكير", Tog(Settings.Sound, v => Settings.Sound = v));
        var test = new UiButton("أرني تذكيراً الآن");
        test.Click += (_, _) => ShowReminderNow?.Invoke();
        c.Row("تجربة", null, test);

        var q = Card("أوقات الهدوء");
        q.Row("تفعيل أوقات الهدوء", "لا تظهر التذكيرات في هذه الفترة (ويمكن الإيقاف ساعة من أيقونة الساعة)", Tog(Settings.QuietEnabled, v => Settings.QuietEnabled = v));
        q.Row("من", null, Combo(HalfHours(), Settings.QuietFrom - Settings.QuietFrom % 30, v => Settings.QuietFrom = v, 120));
        q.Row("إلى", null, Combo(HalfHours(), Settings.QuietTo - Settings.QuietTo % 30, v => Settings.QuietTo = v, 120));
        q.Row("الأذان يظهر رغم الهدوء", "تنبيه دخول وقت الصلاة لا يُكتم في أوقات الهدوء ولا عند الإيقاف المؤقت", Tog(Settings.AdhanThroughQuiet, v => Settings.AdhanThroughQuiet = v));

        var s = Card("تذكيرات خاصة");
        s.Row("مواسم التقويم الهجري", "العشر من ذي الحجة، يوم عرفة، تاسوعاء وعاشوراء، والأيام البيض كل شهر (أحاديث صحيحة)",
            Tog(Settings.HijriEventsOn, v => Settings.HijriEventsOn = v));
        s.Row("تذكيرات الجمعة", "سورة الكهف، الإكثار من الصلاة على النبي ﷺ، وساعة الإجابة آخر العصر", Tog(Settings.FridayReminders, v => Settings.FridayReminders = v));
        s.Row("أذكار الصباح والمساء في وقتها", "بعد الفجر وبعد العصر إن كانت المواقيت مفعّلة، وإلا في الوقتين التاليين", Tog(Settings.TimedAdhkar, v => Settings.TimedAdhkar = v));
        s.Row("وقت أذكار الصباح", "يُستخدم فقط عند إيقاف مواقيت الصلاة", Combo(HalfHours(), Settings.MorningAt - Settings.MorningAt % 30, v => Settings.MorningAt = v, 120));
        s.Row("وقت أذكار المساء", "يُستخدم فقط عند إيقاف مواقيت الصلاة", Combo(HalfHours(), Settings.EveningAt - Settings.EveningAt % 30, v => Settings.EveningAt = v, 120));
    }

    // ═════════════ مواقيت الصلاة ═════════════
    void PagePrayer()
    {
        var today = new Label { AutoSize = true, ForeColor = Theme.Text, BackColor = Theme.Bg, Padding = new Padding(16, 10, 16, 10), UseMnemonic = false,
                                Font = Theme.Font(11f), MaximumSize = new Size(CardWidth - 64, 0) };
        NumericUpDown latBox = null, lonBox = null, tzBox = null;
        void Refresh()
        {
            try
            {
                var t = PrayerTimes.ForSettings(DateTime.Today);
                today.Text = Hijri.Today + "\n" + string.Join("    ", PrayerTimes.Names.Select((n, i) => n + " " + t[i].ToString("HH:mm")));
            }
            catch (Exception ex) { Log.Error("Prayer preview", ex); today.Text = "تعذّر الحساب لهذه الإحداثيات"; }
            bool manual = Settings.CityKey == PrayerTimes.ManualKey;
            foreach (var b in new[] { latBox, lonBox, tzBox }) if (b != null) b.Enabled = manual;
        }

        var c = Card("المدينة وطريقة الحساب");
        c.Row("تفعيل مواقيت الصلاة", "تنبيه هادئ قبل الأذان وعنده، و«الصلاة القادمة» في الصفحة الرئيسية وأيقونة الساعة",
            Tog(Settings.PrayerEnabled, v => Settings.PrayerEnabled = v));
        var cities = PrayerTimes.Cities.OrderBy(x => x.Country == "مصر" ? 0 : 1).ThenBy(x => x.Country, StringComparer.Ordinal).ThenBy(x => x.Name, StringComparer.Ordinal).Select(x => (x.Key, x.Country + " — " + x.Name)).Append((PrayerTimes.ManualKey, "يدوي (خط العرض والطول)"));
        c.Row("المدينة", "الحساب كله على جهازك؛ التوقيت الصيفي يُطبَّق تلقائياً", Combo(cities, Settings.CityKey, v => { Settings.CityKey = v; Refresh(); }, 260));
        NumericUpDown Num(decimal min, decimal max, int dec, double val, Action<double> set)
        {
            var n = new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = dec, Increment = dec > 0 ? 0.0001m : 0.5m, Width = 120,
                                        Value = (decimal)Math.Clamp(val, (double)min, (double)max), BackColor = Theme.Bg, ForeColor = Theme.Text, RightToLeft = RightToLeft.No };
            n.ValueChanged += (_, _) => { set((double)n.Value); Save(); Refresh(); };
            return n;
        }
        latBox = Num(-66, 66, 4, Settings.Lat, v => Settings.Lat = v);
        lonBox = Num(-180, 180, 4, Settings.Lon, v => Settings.Lon = v);
        tzBox = Num(-12, 14, 1, Settings.ManualUtcOffset, v => Settings.ManualUtcOffset = v);
        tzBox.Increment = 0.5m;
        c.Row("خط العرض", "للخيار «يدوي» فقط (شمالاً موجب)", latBox);
        c.Row("خط الطول", "للخيار «يدوي» فقط (شرقاً موجب)", lonBox);
        c.Row("فرق التوقيت عن غرينتش", "للخيار «يدوي» فقط، مثال: مصر +٢ (+٣ صيفاً)", tzBox);
        c.Row("طريقة الحساب", "الافتراضي: الهيئة المصرية العامة للمساحة",
            Combo(PrayerTimes.Methods.Select(m => (m.Key, m.Name)), Settings.Method, v => { Settings.Method = v; Refresh(); }, 260));
        var asr = new Segments(new[] { "الجمهور (المِثل)", "الحنفي (المِثلان)" }, Settings.AsrHanafi ? 1 : 0);
        asr.Changed += v => { Settings.AsrHanafi = v == 1; Save(); Refresh(); };
        c.Row("حساب العصر", null, asr);
        var compass = new QiblaCompass { Size = new Size(150, 150) };
        void UpdQibla() { var (la, lo) = PrayerTimes.Location(); compass.Degrees = PrayerTimes.Qibla(la, lo); }
        UpdQibla();
        c.Row("اتجاه القبلة", "بالدرجات من الشمال الجغرافي باتجاه عقارب الساعة. وجّه أعلى البوصلة نحو الشمال (بوصلة الهاتف مثلاً)", compass);
        Settings.Changed -= _qiblaHook;
        _qiblaHook = () => { if (!compass.IsDisposed) UpdQibla(); };
        Settings.Changed += _qiblaHook;

        var n = Card("التنبيهات");
        n.Row("تنبيه قبل الأذان", null, Combo(new[] { 0, 5, 10, 15, 20, 30 }.Select(m => (m, m == 0 ? "بدون" : ArabicText.Num(m) + " دقيقة")), Settings.PreAdhanMinutes, v => Settings.PreAdhanMinutes = v, 140));
        n.Row("تنبيه عند دخول الوقت", null, Tog(Settings.AdhanNotify, v => Settings.AdhanNotify = v));

        var a = Card("تعديل يدوي بالدقائق");
        var adj = new FlowLayoutPanel { AutoSize = true, RightToLeft = RightToLeft.Yes, BackColor = Theme.Card, MaximumSize = new Size(CardWidth - 32, 0) };
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            var box = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, BackColor = Theme.Card, Margin = new Padding(0, 0, 12, 4) };
            box.Controls.Add(new Label { Text = PrayerTimes.Names[i], AutoSize = true, ForeColor = Theme.SubText, Font = Theme.Font(9.5f), UseMnemonic = false });
            var nb = new NumericUpDown { Minimum = -30, Maximum = 30, Value = Settings.Adjust[i], Width = 70, BackColor = Theme.Bg, ForeColor = Theme.Text, RightToLeft = RightToLeft.No, AccessibleName = "تعديل " + PrayerTimes.Names[i] };
            nb.ValueChanged += (_, _) => { Settings.Adjust[k] = (int)nb.Value; Save(); Refresh(); };
            box.Controls.Add(nb);
            adj.Controls.Add(box);
        }
        a.Full(adj);

        var rc = Card("رمضان");
        rc.Row("وضع رمضان", "يعمل تلقائياً في شهر رمضان فقط: عدّاد الإفطار والإمساك في الصفحة الرئيسية",
            Tog(Settings.RamadanMode, v => Settings.RamadanMode = v));
        rc.Row("تنبيه السحور والإفطار", "إشعار هادئ قبل الفجر للسحور، وقبل المغرب للإفطار (يحتاج تفعيل المواقيت)",
            Tog(Settings.RamadanReminders, v => Settings.RamadanReminders = v));
        rc.Row("تنبيه السحور قبل الفجر بـ", null, Combo(new[] { 15, 30, 45, 60, 90 }.Select(m => (m, ArabicText.Num(m) + " دقيقة")), Settings.SuhoorMinutes, v => Settings.SuhoorMinutes = v, 140));
        rc.Row("تنبيه الإفطار قبل المغرب بـ", null, Combo(new[] { 5, 10, 15, 30 }.Select(m => (m, ArabicText.Num(m) + " دقيقة")), Settings.IftarMinutes, v => Settings.IftarMinutes = v, 140));
        rc.Row("عشاء رمضان بتوقيت أم القرى", "العشاء بعد المغرب بساعتين في رمضان بدلاً من ساعة ونصف (لطريقة أم القرى فقط)",
            Tog(Settings.RamadanIsha, v => { Settings.RamadanIsha = v; Refresh(); }));

        var t = Card("مواقيت اليوم والتاريخ الهجري");
        var hj = new Segments(new[] { "−١ يوم", "بدون", "+١ يوم" }, Math.Clamp(Settings.HijriAdjust + 1, 0, 2));
        hj.Changed += v => { Settings.HijriAdjust = v - 1; Save(); Refresh(); };
        t.Row("تصحيح التاريخ الهجري", "إن اختلفت رؤية الهلال في بلدك عن تقويم أم القرى", hj);
        t.Full(today);
        Refresh();
    }

    // ═════════════ القراءة ═════════════
    void PageRead()
    {
        var d = Card("التشكيل");
        var sample = new Label { AutoSize = true, BackColor = Theme.Bg, ForeColor = Theme.Text, Padding = new Padding(16, 10, 16, 10), UseMnemonic = false,
                                 MaximumSize = new Size(CardWidth - 64, 0), Font = Theme.Font(12f) };
        const string text = "قال تعالى: ﴿فَاذْكُرُونِي أَذْكُرْكُمْ وَاشْكُرُوا لِي وَلَا تَكْفُرُونِ﴾ (البقرة: 152)، وَالذِّكْرُ حَيَاةُ الْقُلُوبِ.";
        Toggle verseToggle = null;
        void Upd() { sample.Text = ArabicText.Display(text); if (verseToggle != null) verseToggle.Enabled = !Settings.ShowDiacritics; }
        d.Row("إظهار التشكيل", "عند الإخفاء يبقى النص الأصلي كاملاً في البرنامج، ويعود التشكيل فوراً عند التفعيل",
            Tog(Settings.ShowDiacritics, v => { Settings.ShowDiacritics = v; Upd(); }));
        verseToggle = Tog(Settings.HideVerseDiacritics, v => { Settings.HideVerseDiacritics = v; Upd(); });
        d.Row("إخفاء التشكيل من الآيات أيضاً", "غير مستحسن: الآيات تبقى مشكولة افتراضياً حتى لا تُقرأ خطأً", verseToggle);
        d.Full(sample);
        Upd();

        var r = Card("التقدم في القراءة");
        r.Row("حفظ موضع القراءة و«مقروء»", "يتذكر أين توقفت في كل قصة ونسبة ما قرأت منها", Tog(Settings.TrackRead, v => Settings.TrackRead = v));
        r.Row("إظهار علامة «✓ مقروء»", "في فهارس القصص", Tog(Settings.ShowReadBadge, v => Settings.ShowReadBadge = v));
        r.Row("إظهار وقت القراءة المتوقع", "لكل قصة ولكل فصل", Tog(Settings.ShowReadingTime, v => Settings.ShowReadingTime = v));
        foreach (var (key, name) in StorySections)
            r.Row("تتبّع: " + name, null, Tog(Settings.TrackedSections.Contains(key), v => { if (v) Settings.TrackedSections.Add(key); else Settings.TrackedSections.Remove(key); }));
        var resetCombo = Combo(StorySections.Select(s => (s.Key, s.Name)), StorySections[0].Key, _ => { }, 200);
        var resetBtn = new UiButton("تصفير");
        resetBtn.Click += (_, _) =>
        {
            var (key, name) = StorySections[resetCombo.SelectedIndex];
            if (Confirm("سيتم مسح علامات «مقروء» ومواضع القراءة في قسم «" + name + "» فقط. متأكد؟")) Database.ClearProgress(key);
        };
        var resetRow = new FlowLayoutPanel { AutoSize = true, RightToLeft = RightToLeft.Yes, BackColor = Theme.Card, WrapContents = false };
        resetRow.Controls.Add(resetCombo);
        resetRow.Controls.Add(resetBtn);
        r.Row("تصفير التقدم لقسم", null, resetRow);

        var p = Card("خطة القراءة");
        Control planStartLabel = null;
        void UpdStart() { if (planStartLabel != null) ((Label)planStartLabel.Controls[0]).Text = "بدأت الخطة: " + (Settings.PlanEnabled ? ReadingPlan.Start.ToString("yyyy/MM/dd") : "—"); }
        p.Row("تفعيل خطة القراءة", "قصة واحدة كل فترة بالترتيب، مع بطاقة في الصفحة الرئيسية وتذكير في موعدها",
            Tog(Settings.PlanEnabled, v =>
            {
                Settings.PlanEnabled = v;
                if (v && Settings.PlanStart.Length == 0) Settings.PlanStart = ReadingPlan.TodayText();
                UpdStart();
            }));
        p.Row("ماذا تقرأ؟", null, Combo(new[] { ("prophets", "قصص الأنبياء"), ("seerah", "السيرة النبوية"), ("both", "الأنبياء ثم السيرة") }, Settings.PlanScope, v => Settings.PlanScope = v, 200));
        int[] paces = { 1, 2, 3, 7 };
        var pace = new Segments(new[] { "كل يوم", "كل يومين", "كل ٣ أيام", "كل أسبوع" }, Math.Max(0, Array.IndexOf(paces, Settings.PlanEveryDays)));
        pace.Changed += v => { Settings.PlanEveryDays = paces[v]; Save(); };
        p.Row("الوتيرة", "القصص الطويلة تحتاج ١٠–١٥ دقيقة؛ «كل أسبوع» مناسبة للبداية", pace);
        p.Row("وقت التذكير", null, Combo(HalfHours(), Settings.PlanAt - Settings.PlanAt % 30, v => Settings.PlanAt = v, 120));
        var restart = new UiButton("ابدأ الخطة من اليوم");
        restart.Click += (_, _) =>
        {
            if (!Confirm("ستبدأ مواعيد الخطة من اليوم (القصص المقروءة تبقى محسوبة). متأكد؟")) return;
            Settings.PlanStart = ReadingPlan.TodayText();
            Save();
            UpdStart();
        };
        planStartLabel = p.Row("بدء الخطة", null, restart);
        UpdStart();

        var qc = Card("ورد القرآن");
        qc.Row("بطاقة الورد اليومي", "تقرأ من مصحفك، وتسجّل هنا ما قرأت بضغطة: صفحات اليوم، وموضعك في الختمة، والأيام المتتالية",
            Tog(Settings.QuranWird, v => Settings.QuranWird = v));
        int[] wird = { 2, 4, 5, 10, 20, 40 };
        var wirdSeg = new Segments(new[] { "٢", "٤", "٥", "١٠", "جزء", "جزءان" }, Math.Max(0, Array.IndexOf(wird, Settings.QuranPages)));
        wirdSeg.Changed += v => { Settings.QuranPages = wird[v]; Save(); };
        qc.Row("مقدار الورد (صفحات يومياً)", "جزء كل يوم = ختمة في شهر تقريباً؛ ٤ صفحات = ختمة في نحو خمسة أشهر", wirdSeg);

        var o = Card("أدوات القراءة");
        o.Row("المفضلة", "زر ☆ في القصص والأذكار، وقسم «المفضلة» في القائمة", Tog(Settings.FavoritesEnabled, v => Settings.FavoritesEnabled = v));
        o.Row("قصص للأطفال", "قسم بقصص الأنبياء مبسّطة بلغة سهلة وخط أكبر، مع «ماذا نتعلّم؟» في آخر كل قصة",
            Tog(Settings.KidsMode, v => Settings.KidsMode = v));
        o.Row("العلامات على الفقرات", "زر الفأرة الأيمن على أي فقرة ← «ضع علامة»؛ تظهر في «المفضلة» وقائمة الفصول",
            Tog(Settings.BookmarksEnabled, v => Settings.BookmarksEnabled = v));
        o.Row("أزرار تكبير/تصغير الخط", "في شريط أدوات صفحة القراءة", Tog(Settings.FontButtons, v => Settings.FontButtons = v));
        var clearFav = new UiButton("مسح كل المفضلة");
        clearFav.Click += (_, _) => { if (Confirm("سيتم حذف كل ما في المفضلة. متأكد؟")) Database.ClearFavorites(); };
        o.Row("المفضلة المحفوظة", null, clearFav);
    }

    // ═════════════ النظام ═════════════
    void PageSystem()
    {
        var c = Card("التشغيل");
        c.Row("التشغيل مع بدء ويندوز", "يبدأ مخفياً بجوار الساعة (بلا صلاحيات مسؤول)", Tog(Settings.RunAtStartup, v => Settings.RunAtStartup = v));
        c.Row("إغلاق النافذة يُبقي ثغر في الخلفية", "عند الإيقاف: زر الإغلاق يُنهي البرنامج تماماً", Tog(Settings.CloseToTray, v => Settings.CloseToTray = v));

        var b = Card("النسخ الاحتياطي");
        var exp = new UiButton("حفظ نسخة احتياطية…");
        exp.Click += (_, _) =>
        {
            using var dlg = new SaveFileDialog { Filter = "نسخة ثغر الاحتياطية (*.thaghr.json)|*.thaghr.json", FileName = $"thaghr-backup-{DateTime.Today:yyyy-MM-dd}.thaghr.json" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try { Database.Export(dlg.FileName); Info("تم حفظ النسخة الاحتياطية."); }
            catch (Exception ex) { Log.Error("Export", ex); Info("تعذّر حفظ الملف. تأكد من أن المجلد قابل للكتابة."); }
        };
        b.Row("تصدير", "الإعدادات والمفضلة والتقدم في القراءة وسجل السبحة في ملف واحد", exp);
        var imp = new UiButton("استعادة من نسخة…");
        imp.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog { Filter = "نسخة ثغر الاحتياطية (*.thaghr.json)|*.thaghr.json|كل الملفات|*.*" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            if (!Confirm("ستُستبدل بياناتك الحالية بمحتوى النسخة الاحتياطية. متأكد؟")) return;
            try { Database.Import(dlg.FileName); Settings.Load(); Save(); QueueRebuild(); Info("تمت الاستعادة."); }
            catch (Exception ex) { Log.Error("Import", ex); Info("هذا الملف ليس نسخة احتياطية صالحة لثغر. لم يتغير شيء."); }
        };
        b.Row("استيراد", "يستبدل بياناتك الحالية (تُطلب موافقتك أولاً)", imp);

        var cp = Card("حزم التصحيح");
        var cpInfo = cp.Row("التصحيحات المثبتة: " + ArabicText.Num(CorrectionPacks.Count), "يرسلها مراجع شرعي ملفاً واحداً ‎.thaghr-pack لتصحيح نص قصة دون إعادة بناء البرنامج", null);
        var cpImport = new UiButton("استيراد حزمة تصحيح…");
        cpImport.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog { Filter = "حزمة تصحيح ثغر (*.thaghr-pack)|*.thaghr-pack" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                // الحزمة غير موقّعة: يرى المستخدم ما سيتغير بالضبط قبل أن يحل محل النص الأصلي
                int n = CorrectionPacks.Import(dlg.FileName, changes => Confirm(
                    "ستغيّر هذه الحزمة النصوص التالية، وستظهر في القارئ بعلامة «نص مصحَّح على هذا الجهاز»:\n\n• " +
                    string.Join("\n• ", changes.Take(15)) + (changes.Count > 15 ? $"\n… و{ArabicText.Num(changes.Count - 15)} غيرها" : "") +
                    "\n\nثبّتها فقط إن كانت من مراجع تثق به. هل تريد التثبيت؟"));
                if (n == 0) return;
                Settings.Save();   // يحدّث النافذة الرئيسية بالنص الجديد
                ((Label)cpInfo.Controls[0]).Text = "التصحيحات المثبتة: " + ArabicText.Num(CorrectionPacks.Count);
                Info($"تم تثبيت {ArabicText.Num(n)} ملف تصحيح.");
            }
            catch (InvalidDataException ex) { Info("لم تُثبَّت الحزمة: " + ex.Message); }
            catch (Exception ex) { Log.Error("Pack import", ex); Info("تعذّر فتح الحزمة. تأكد أنها ملف ‎.thaghr-pack صحيح."); }
        };
        cp.Row("إضافة تصحيح", "يُتحقق من الحزمة كاملة قبل تثبيتها، ولا يُقبل إلا ملفات القصص والأسئلة", cpImport);
        var cpRemove = new UiButton("إزالة كل التصحيحات");
        cpRemove.Click += (_, _) =>
        {
            if (!Confirm("سيعود نص القصص كما جاء مع البرنامج. متأكد؟")) return;
            CorrectionPacks.RemoveAll();
            Settings.Save();
            ((Label)cpInfo.Controls[0]).Text = "التصحيحات المثبتة: " + ArabicText.Num(CorrectionPacks.Count);
        };
        cp.Row("العودة للنص الأصلي", null, cpRemove);

        var d = Card("مكان البيانات");
        d.Row(Database.DataDir, "كل بياناتك هنا فقط، على جهازك. لا يُرسل شيء إلى الإنترنت.", null);
    }

    // ═════════════ حول ═════════════
    void PageAbout()
    {
        var c = Card(null);
        var head = new FlowLayoutPanel { AutoSize = true, RightToLeft = RightToLeft.Yes, BackColor = Theme.Card, WrapContents = false };
        head.Controls.Add(new LogoBox { Size = new Size(96, 96), Margin = new Padding(0, 0, 0, 0) });
        var names = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, BackColor = Theme.Card, Margin = new Padding(0, 8, 16, 0) };
        names.Controls.Add(new Label { Text = "ثغر", Font = Theme.Font(22f, FontStyle.Bold), ForeColor = Theme.Gold, AutoSize = true, UseMnemonic = false });
        names.Controls.Add(new Label { Text = "«اذكر ربك وكن على ثغرك»", Font = Theme.Font(11f), ForeColor = Theme.Text, AutoSize = true, UseMnemonic = false });
        names.Controls.Add(new Label { Text = "الإصدار " + Application.ProductVersion.Split('+')[0], Font = Theme.Font(9.5f), ForeColor = Theme.SubText, AutoSize = true, UseMnemonic = false });
        head.Controls.Add(names);
        c.Full(head);
        c.Row("يعمل بلا إنترنت تماماً", "لا يتصل بأي خادم، ولا يجمع أي بيانات، وكل المحتوى داخل البرنامج.", null);

        var s = Card("مصادر المحتوى");
        s.Row("القرآن الكريم وتفاسير ابن كثير والطبري والسعدي", null, null);
        s.Row("صحيحا البخاري ومسلم وكتب السنن، وحصن المسلم", null, null);
        s.Row("قصص الأنبياء والبداية والنهاية لابن كثير", null, null);
        s.Row("الرحيق المختوم، سيرة ابن هشام، زاد المعاد، فقه السيرة", null, null);
        s.Row("كل قصة تنتهي بمصادرها، وما يحتاج مراجعة مدوّن في CONTENT_REVIEW.md", null, null);

        var f = Card("الخطوط");
        f.Row("Cairo", "© The Cairo Project Authors — رخصة SIL Open Font License 1.1", null);
        f.Row("Amiri", "© The Amiri Project Authors — رخصة SIL Open Font License 1.1", null);
    }

    bool Confirm(string msg) =>
        MessageBox.Show(this, msg, "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2,
            MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign) == DialogResult.Yes;

    void Info(string msg) =>
        MessageBox.Show(this, msg, "ثغر", MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1,
            MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Settings.Changed -= RebuildIfThemeChanged;
        Settings.Changed -= _qiblaHook;
        if (_open == this) _open = null;
        base.OnFormClosed(e);
    }
}

/// <summary>الشعار مرسوماً (لا صورة مخزنة)</summary>
public class LogoBox : Control
{
    public LogoBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        TabStop = false;
        AccessibleName = "شعار ثغر";
        AccessibleRole = AccessibleRole.Graphic;
    }

    protected override void OnPaint(PaintEventArgs e) => Logo.Draw(e.Graphics, new RectangleF(0, 0, Width, Height), Width <= 24);
}
