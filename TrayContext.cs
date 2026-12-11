namespace Thaghr;

/// <summary>
/// قلب التطبيق في الخلفية: أيقونة الـ Tray + مؤقتان فقط:
/// ١) التذكير الدوري كل N دقيقة، ٢) مؤقت «الحدث القادم» يُضبط على موعد الحدث التالي بالضبط
/// (أذان، تنبيه قبل الأذان، أذكار الصباح/المساء، تذكيرات الجمعة) فلا يستيقظ المعالج بينهما.
/// </summary>
public class TrayContext : ApplicationContext
{
    readonly NotifyIcon _tray;
    readonly System.Windows.Forms.Timer _timer = new();
    readonly System.Windows.Forms.Timer _eventTimer = new();
    readonly ToolStripMenuItem _snoozeItem, _resumeItem;
    readonly ContextMenuStrip _menu;
    Font _menuFont;
    MainForm _main;
    Item _last;
    DateTime _snoozeUntil = DateTime.MinValue;
    DateTime _lastEventFired = DateTime.Now;
    Palette _palette = Theme.P;
    float _scale = Theme.Scale;

    /// <summary>حدث مجدول: إشعار (Toast) أو عمل صامت (Run) مثل تبديل السمة الليلية</summary>
    record Scheduled(DateTime At, Item Toast, string OpenSection, Action Run = null, bool Adhan = false);

    public TrayContext(bool startHidden)
    {
        _menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
        _ui = SynchronizationContext.Current;   // إنشاء أول عنصر واجهة يثبّت سياق WinForms
        _menu.Items.Add("فتح ثغر", null, (_, _) => ShowMain());
        _menu.Items.Add("أرني تذكيراً الآن", null, (_, _) => ShowReminder(force: true));
        _snoozeItem = new ToolStripMenuItem("إيقاف التذكير مؤقتاً");
        _snoozeItem.DropDownItems.Add("٣٠ دقيقة", null, (_, _) => SetSnooze(DateTime.Now.AddMinutes(30)));
        _snoozeItem.DropDownItems.Add("ساعة", null, (_, _) => SetSnooze(DateTime.Now.AddHours(1)));
        _snoozeItem.DropDownItems.Add("حتى صباح الغد", null, (_, _) => SetSnooze(DateTime.Today.AddDays(1).AddMinutes(Settings.MorningAt)));
        _snoozeItem.DropDownItems.Add(new ToolStripSeparator());
        _resumeItem = new ToolStripMenuItem("استئناف التذكير الآن", null, (_, _) => SetSnooze(DateTime.MinValue));
        _snoozeItem.DropDownItems.Add(_resumeItem);
        _menu.Items.Add(_snoozeItem);
        // الإيقاف المؤقت يبقى بعد إعادة التشغيل
        if (DateTime.TryParse(Database.GetSetting("snooze_until"), System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var until) && until > DateTime.Now) _snoozeUntil = until;
        UpdateSnoozeItems();
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("الإعدادات", null, (_, _) => OpenSettings());
        _menu.Items.Add("خروج", null, (_, _) => ExitApp());
        StyleMenu();

        _tray = new NotifyIcon { Icon = Theme.TrayIcon, Text = "ثغر", Visible = true, ContextMenuStrip = _menu };
        _tray.DoubleClick += (_, _) => ShowMain();
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowMain(); };
        _tray.MouseMove += (_, _) => UpdateTooltip();   // يُحسب عند المرور فقط، لا مؤقت كل دقيقة

        _timer.Interval = Settings.IntervalMinutes * 60 * 1000;
        _timer.Tick += (_, _) => ShowReminder(force: false);
        _timer.Start();
        _eventTimer.Tick += (_, _) => OnEventTimer();
        ScheduleNext();

        SettingsForm.ShowReminderNow = () => ShowReminder(force: true);
        Settings.Changed += OnSettingsChanged;
        // بعد السكون أو تغيير الساعة: نعيد حساب الحدث القادم
        Microsoft.Win32.SystemEvents.TimeChanged += OnClockChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerChanged;
        // إغلاق ويندوز أو تسجيل الخروج: إزالة الأيقونة حتى لا تبقى «شبحاً» في الـ Tray
        Application.ApplicationExit += (_, _) => Cleanup();

        if (!startHidden) ShowMain(); else TrimMemory();
    }

    void OnClockChanged(object s, EventArgs e) => BeginOnUi(ScheduleNext);
    void OnPowerChanged(object s, Microsoft.Win32.PowerModeChangedEventArgs e) { if (e.Mode == Microsoft.Win32.PowerModes.Resume) BeginOnUi(ScheduleNext); }
    // SystemEvents تأتي من خيط آخر؛ القائمة قد لا يكون لها مقبض نافذة بعد، فنرسل عبر سياق خيط الواجهة نفسه
    void BeginOnUi(Action a) => _ui?.Post(_ => { if (!_cleaned) a(); }, null);
    SynchronizationContext _ui;

    void StyleMenu()
    {
        var old = _menuFont;   // نتخلص فقط من الخط الذي أنشأناه نحن
        _menu.Font = _menuFont = Theme.Font(10.5f);
        old?.Dispose();
        _menu.Renderer = new ThemedMenuRenderer();
        _menu.BackColor = Theme.Card;
        foreach (ToolStripItem it in _menu.Items) it.ForeColor = Theme.Text;
    }

    bool _cleaned;
    void Cleanup()
    {
        if (_cleaned) return;
        _cleaned = true;
        Settings.Changed -= OnSettingsChanged;
        Microsoft.Win32.SystemEvents.TimeChanged -= OnClockChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPowerChanged;
        _timer.Stop(); _timer.Dispose();
        _eventTimer.Stop(); _eventTimer.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
    }

    void OnSettingsChanged()
    {
        // إعادة تشغيل المؤقت تبدأ العدّ من الصفر، فنفعلها فقط إذا تغيّر الفاصل نفسه
        int interval = Settings.IntervalMinutes * 60 * 1000;
        if (_timer.Interval != interval) { _timer.Stop(); _timer.Interval = interval; _timer.Start(); }
        ScheduleNext();
        StyleMenu();

        bool restyle = Theme.P != _palette || Math.Abs(Theme.Scale - _scale) > 0.001f;
        _palette = Theme.P;
        _scale = Theme.Scale;
        if (_main == null || _main.IsDisposed) return;
        if (!restyle) { _main.Reload(); return; }
        // الثيم أو حجم الخط تغيّر: نعيد بناء النافذة في نفس القسم (أبسط وأضمن من تلوين كل عنصر)
        var state = _main.CurrentSection;
        bool visible = _main.Visible;
        _main.ExitRequested = true;
        _main.Close();
        _main = null;
        if (visible) { ShowMain(); _main.ShowSection(state); }
    }

    // ───────────── الإشعارات ─────────────

    static bool InQuietHours(DateTime t) =>
        Settings.QuietEnabled && IsQuiet(t.Hour * 60 + t.Minute, Settings.QuietFrom, Settings.QuietTo);

    /// <summary>هل الدقيقة m (من بداية اليوم) داخل الفترة [from, to)؟ الفترة قد تعبر منتصف الليل</summary>
    public static bool IsQuiet(int m, int from, int to) =>
        from != to && (from < to ? m >= from && m < to : m >= from || m < to);

    bool Silenced => DateTime.Now < _snoozeUntil || InQuietHours(DateTime.Now);

    void Toast(Item item, string openSection = null)
    {
        if (Settings.Sound) System.Media.SystemSounds.Asterisk.Play();
        ToastForm.ShowToast(item, openSection == null ? null : () => { ShowMain(); _main?.ShowSection(openSection); });
    }

    void ShowReminder(bool force)
    {
        if (!force && (!Settings.NotificationsEnabled || Silenced)) return;
        _last = Database.RandomReminder(_last?.Id, Settings.ReminderCats);
        if (_last != null) Toast(_last);
    }

    static Item Note(string body, string source) => new(0, "notice", "", body, source);

    /// <summary>أحداث اليوم والغد المجدولة حسب الإعدادات</summary>
    static IEnumerable<Scheduled> Events(DateTime day)
    {
        DateTime[] t = null;
        if (Settings.PrayerEnabled)
        {
            try { t = PrayerTimes.ForSettings(day); } catch (Exception ex) { Log.Error("Prayer", ex); }
        }
        if (t != null)
        {
            const string verse = "﴿إِنَّ الصَّلَاةَ كَانَتْ عَلَى الْمُؤْمِنِينَ كِتَابًا مَّوْقُوتًا﴾ (النساء: 103)";
            foreach (int i in new[] { 0, 2, 3, 4, 5 })
            {
                string name = PrayerTimes.Names[i];
                if (day.DayOfWeek == DayOfWeek.Friday && i == 2) name = "الجمعة";
                if (Settings.PreAdhanMinutes > 0)
                    yield return new(t[i].AddMinutes(-Settings.PreAdhanMinutes),
                        Note($"بقي {ArabicText.Num(Settings.PreAdhanMinutes)} {(Settings.PreAdhanMinutes <= 10 ? "دقائق" : "دقيقة")} على صلاة {name} ({t[i]:HH:mm})", "تهيّأ بالوضوء، فالصلاة على وقتها من أحب الأعمال إلى الله"), null);
                if (Settings.AdhanNotify)
                    yield return new(t[i], Note($"حان الآن وقت صلاة {name}", verse), null, Adhan: true);
            }
        }
        if (Settings.TimedAdhkar)
        {
            var morning = t != null ? t[0].AddMinutes(20) : day.AddMinutes(Settings.MorningAt);
            var evening = t != null ? t[3].AddMinutes(15) : day.AddMinutes(Settings.EveningAt);
            yield return new(morning, Note("حان وقت أذكار الصباح ☀", "اضغط هنا لفتحها"), "adhkar:morning");
            yield return new(evening, Note("حان وقت أذكار المساء", "اضغط هنا لفتحها"), "adhkar:evening");
        }
        if (t != null && Settings.RamadanMode && Settings.RamadanReminders && Hijri.IsRamadan(day, Settings.HijriAdjust))
        {
            if (Settings.SuhoorMinutes > 0)
                yield return new(t[0].AddMinutes(-Settings.SuhoorMinutes),
                    Note($"وقت السحور: الإمساك (أذان الفجر) الساعة {t[0]:HH:mm}", "«تَسَحَّرُوا فَإِنَّ فِي السَّحُورِ بَرَكَةً» (متفق عليه)"), null);
            if (Settings.IftarMinutes > 0)
                yield return new(t[4].AddMinutes(-Settings.IftarMinutes),
                    Note($"اقترب الإفطار ({t[4]:HH:mm})، أكثِر من الدعاء فللصائم دعوة", "«ذَهَبَ الظَّمَأُ وَابْتَلَّتِ الْعُرُوقُ وَثَبَتَ الْأَجْرُ إِنْ شَاءَ اللَّهُ» (أبو داود، وحسّنه الألباني)"), null);
        }
        if (Settings.PlanEnabled && ReadingPlan.IsReminderDay(day))
        {
            StoryRow next = null;
            try { next = ReadingPlan.Get().Next; } catch (Exception ex) { Log.Error("Plan", ex); }
            if (next != null)
                yield return new(day.AddMinutes(Settings.PlanAt),
                    Note($"خطة القراءة: موعد قصة جديدة ← {next.Title}", "اضغط هنا لتبدأ القراءة"), $"story:{next.Section}:{next.Ord}");
        }
        if (Settings.HijriEventsOn)
            foreach (var ev in HijriEvents.For(day, Settings.HijriAdjust))
                yield return new(day.AddMinutes(ev.Minute), Note(ev.Text, ev.Source), global::Thaghr.MainForm.Home);
        if (Settings.NightAuto)
        {
            // تبديل السمة عند الفجر والمغرب (صامت)
            var dawn = t != null ? t[0] : day.AddHours(6);
            var dusk = t != null ? t[4] : day.AddHours(18);
            foreach (var at in new[] { dawn, dusk })
                yield return new(at.AddSeconds(30), null, null, () => Settings.Save());
        }
        bool kahfDone = Database.GetSetting("kahf_done") == day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (Settings.FridayReminders && day.DayOfWeek == DayOfWeek.Friday && !kahfDone)
        {
            yield return new(day.AddHours(9), Note("«مَنْ قَرَأَ سُورَةَ الْكَهْفِ يَوْمَ الْجُمُعَةِ أَضَاءَ لَهُ مِنَ النُّورِ مَا بَيْنَ الْجُمُعَتَيْنِ»",
                "رواه الحاكم والبيهقي، وصححه الألباني (صحيح الجامع 6470) · اضغط هنا"), global::Thaghr.MainForm.Home);
        }
        if (Settings.FridayReminders && day.DayOfWeek == DayOfWeek.Friday)
        {
            yield return new(day.AddHours(11), Note("«إِنَّ مِنْ أَفْضَلِ أَيَّامِكُمْ يَوْمَ الْجُمُعَةِ … فَأَكْثِرُوا عَلَيَّ مِنَ الصَّلَاةِ فِيهِ، فَإِنَّ صَلَاتَكُمْ مَعْرُوضَةٌ عَلَيَّ»",
                "رواه أبو داود (1047)، وصححه الألباني"), null);
            var lastHour = t != null ? t[4].AddMinutes(-45) : day.AddHours(16.5);
            yield return new(lastHour, Note("ساعة الإجابة: «فَالْتَمِسُوهَا آخِرَ سَاعَةٍ بَعْدَ الْعَصْرِ» — أكثِر من الدعاء الآن",
                "رواه أبو داود (1048) والنسائي، وصححه الألباني"), null);
        }
    }

    List<Scheduled> Upcoming() =>
        Events(DateTime.Today).Concat(Events(DateTime.Today.AddDays(1))).Where(e => e.At > _lastEventFired).OrderBy(e => e.At).ToList();

    void ScheduleNext()
    {
        _eventTimer.Stop();
        if (_cleaned) return;
        var next = Upcoming().FirstOrDefault();
        // لا حدث خلال يومين؟ نراجع بعد ٦ ساعات (تحسّباً لتغير الإعدادات/التاريخ)
        double ms = next == null ? 6 * 3600_000 : Math.Clamp((next.At - DateTime.Now).TotalMilliseconds, 1000, 6 * 3600_000);
        _eventTimer.Interval = (int)ms;
        _eventTimer.Start();
    }

    void OnEventTimer()
    {
        var now = DateTime.Now;
        var due = Upcoming().Where(e => e.At <= now.AddSeconds(5)).ToList();
        _lastEventFired = now.AddSeconds(5);
        // بعد سكون طويل: نتجاهل ما فات بأكثر من ١٠ دقائق بدل عرض سيل من الإشعارات القديمة
        // الأعمال الصامتة (تبديل السمة) تُنفَّذ دائماً حتى لو تأخرت أو كان التذكير متوقفاً
        foreach (var e in due.Where(e => e.Run != null)) e.Run();
        // كل ما حلّ معاً يظهر متتابعاً (الإشعار الواحد يُغلق سابقه)، والأذان يتجاوز الهدوء إن اختار المستخدم ذلك
        var shows = due.Where(e => e.Toast != null && now - e.At < TimeSpan.FromMinutes(10) &&
                                   (!Silenced || e.Adhan && Settings.AdhanThroughQuiet)).ToList();
        for (int i = 0; i < shows.Count; i++)
        {
            var e = shows[i];
            if (i == 0) { Toast(e.Toast, e.OpenSection); continue; }
            var later = new System.Windows.Forms.Timer { Interval = i * 7000 };
            later.Tick += (_, _) => { later.Dispose(); if (!_cleaned) Toast(e.Toast, e.OpenSection); };
            later.Start();
        }
        UpdateSnoozeItems();
        ScheduleNext();
    }

    void UpdateTooltip()
    {
        string text = "ثغر";
        if (DateTime.Now < _snoozeUntil) text += " — التذكير متوقف حتى " + _snoozeUntil.ToString("HH:mm");
        else if (Settings.PrayerEnabled)
        {
            try
            {
                var (name, at) = PrayerTimes.Next(DateTime.Now);
                var left = at - DateTime.Now;
                if (name.Length > 0)
                    text += $" — {name} بعد " + (left.TotalMinutes < 60 ? $"{ArabicText.Num((int)Math.Ceiling(left.TotalMinutes))} د" : $"{ArabicText.Num((int)left.TotalHours)} س {ArabicText.Num(left.Minutes)} د");
            }
            catch { }
        }
        if (text.Length > 63) text = text[..63];   // حد ويندوز لنص التلميح
        if (_tray.Text != text) _tray.Text = text;
    }

    void SetSnooze(DateTime until)
    {
        _snoozeUntil = until;
        Database.SetSetting("snooze_until", until.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
        UpdateSnoozeItems();
    }

    void UpdateSnoozeItems()
    {
        bool on = DateTime.Now < _snoozeUntil;
        _snoozeItem.Text = on ? "التذكير متوقف حتى " + (_snoozeUntil.Date > DateTime.Today ? "الغد " : "") + _snoozeUntil.ToString("HH:mm") : "إيقاف التذكير مؤقتاً";
        _resumeItem.Enabled = on;
    }

    // ───────────── النوافذ ─────────────

    /// <summary>تنبيه لمرة واحدة: إغلاق النافذة لا يُنهي التطبيق</summary>
    void ShowTrayHintOnce()
    {
        if (Database.GetSetting("tray_hint_shown") == "1") return;
        Database.SetSetting("tray_hint_shown", "1");
        _tray.ShowBalloonTip(4000, "ثغر ما زال يعمل", "التطبيق في أيقونة الساعة بجوار الوقت. للخروج: زر الفأرة الأيمن ← خروج.", ToolTipIcon.None);
    }

    public void ShowMain()
    {
        if (_main == null || _main.IsDisposed)
        {
            var m = new MainForm(OpenSettings);
            _main = m;
            // عند الإغلاق تُحرَّر الذاكرة (يبقى التطبيق في الـ Tray) أو يخرج تماماً حسب الإعدادات
            m.FormClosed += (_, _) =>
            {
                bool user = !m.ExitRequested;
                if (_main == m) _main = null;
                if (user && !Settings.CloseToTray) { ExitApp(); return; }
                TrimMemory();
                if (user) ShowTrayHintOnce();
            };
        }
        if (!_main.Visible) _main.Show();
        if (_main.WindowState == FormWindowState.Minimized) _main.WindowState = FormWindowState.Normal;
        _main.Activate();
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);

    static void TrimMemory()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        try { SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1)); } catch { }
    }

    static void OpenSettings() => SettingsForm.ShowSingle();

    void ExitApp()
    {
        if (_main != null && !_main.IsDisposed) { _main.ExitRequested = true; _main.Close(); }
        foreach (var f in Application.OpenForms.Cast<Form>().ToList()) f.Close();
        Cleanup();
        ExitThread();
    }
}

/// <summary>قوائم السياق بألوان الثيم والتحديد الموحّد</summary>
public class ThemedMenuRenderer : ToolStripProfessionalRenderer
{
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var br = new SolidBrush(Theme.Card);
        e.Graphics.FillRectangle(br, e.AffectedBounds);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
        using var br = new SolidBrush(Theme.Card);
        e.Graphics.FillRectangle(br, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        var r = new Rectangle(3, 1, e.Item.Width - 6, e.Item.Height - 2);
        Ui.DrawSelection(e.Graphics, r, e.Item.Selected && e.Item.Enabled, false);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(Theme.Border);
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Theme.Text : Theme.SubText;
        base.OnRenderItemText(e);
    }
}
