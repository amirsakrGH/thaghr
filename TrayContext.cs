namespace GundiBatout;

/// <summary>قلب التطبيق في الخلفية: أيقونة System Tray + مؤقت الإشعارات (استهلاك شبه معدوم)</summary>
public class TrayContext : ApplicationContext
{
    readonly NotifyIcon _tray;
    readonly System.Windows.Forms.Timer _timer = new();
    readonly ToolStripMenuItem _snoozeItem;
    MainForm _main;
    Item _last;
    DateTime _snoozeUntil = DateTime.MinValue;

    public TrayContext(bool startHidden)
    {
        var menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes, Font = Theme.Font(10.5f) };
        menu.Items.Add("فتح ثغر", null, (_, _) => ShowMain());
        menu.Items.Add("أرني تذكيراً الآن", null, (_, _) => ShowReminder());
        _snoozeItem = new ToolStripMenuItem("إيقاف الإشعارات لمدة ساعة", null, (_, _) => ToggleSnooze());
        menu.Items.Add(_snoozeItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("الإعدادات", null, (_, _) => OpenSettings());
        menu.Items.Add("خروج", null, (_, _) => ExitApp());

        _tray = new NotifyIcon
        {
            Icon = Theme.MakeIcon(),
            Text = "ثغر",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => ShowMain();
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowMain(); };

        _timer.Interval = Settings.IntervalMinutes * 60 * 1000;
        _timer.Tick += (_, _) => OnTick();
        _timer.Start();

        if (!startHidden) ShowMain(); else TrimMemory();
    }

    void OnTick()
    {
        if (!Settings.NotificationsEnabled) return;
        if (DateTime.Now < _snoozeUntil) return;
        ShowReminder();
    }

    void ShowReminder()
    {
        _last = Database.RandomReminder(_last?.Id);
        if (_last != null) ToastForm.ShowToast(_last);
    }

    void ToggleSnooze()
    {
        if (DateTime.Now < _snoozeUntil)
        {
            _snoozeUntil = DateTime.MinValue;
            _snoozeItem.Text = "إيقاف الإشعارات لمدة ساعة";
        }
        else
        {
            _snoozeUntil = DateTime.Now.AddHours(1);
            _snoozeItem.Text = "استئناف الإشعارات الآن";
        }
    }

    void ShowMain()
    {
        if (_main == null || _main.IsDisposed)
        {
            _main = new MainForm(OpenSettings);
            // عند الإغلاق تُحرَّر الذاكرة (يبقى التطبيق في الـ Tray)
            _main.FormClosed += (_, _) => { _main = null; TrimMemory(); };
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

    void OpenSettings()
    {
        using var f = new SettingsForm();
        if (f.ShowDialog() != DialogResult.OK) return;

        _timer.Stop();
        _timer.Interval = Settings.IntervalMinutes * 60 * 1000;
        _timer.Start();

        // إعادة بناء النافذة لتطبيق الألوان الجديدة
        bool wasVisible = _main != null && !_main.IsDisposed && _main.Visible;
        if (_main != null && !_main.IsDisposed)
        {
            _main.ExitRequested = true;
            _main.Close();
        }
        _main = null;
        if (wasVisible) ShowMain();
    }

    void ExitApp()
    {
        _timer.Stop();
        _tray.Visible = false;
        _tray.Dispose();
        if (_main != null && !_main.IsDisposed) { _main.ExitRequested = true; _main.Close(); }
        ExitThread();
    }
}
