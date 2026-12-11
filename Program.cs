namespace Thaghr;

static class Program
{
    const string MutexName = "Thaghr_SingleInstance";
    const string ShowEventName = "Thaghr_ShowWindow";
    const string AppId = "Thaghr.App";

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [STAThread]
    static void Main(string[] args)
    {
#if DEBUG
        if (args.Length == 2 && args[0] == "--make-icon") { Logo.Export(args[1]); return; }
#endif
        // أداة اللقطات (تطوير فقط) تعمل بقفل خاص حتى لا تتعارض مع نسخة مفتوحة من البرنامج
        string lockSuffix = "";
#if DEBUG
        // اللقطات تكتب علامات وتحذفها: بيانات مؤقتة داخل مجلد اللقطات، لا بيانات المستخدم الحقيقية
        if (args.Length == 2 && args[0] == "--snap") { lockSuffix = "_snap" + Environment.ProcessId; Database.DataDir = Path.Combine(Path.GetFullPath(args[1]), "data"); }
#endif
        // نسخة واحدة فقط: التشغيل الثاني يُظهر نافذة النسخة الأولى ثم يخرج
        using var mutex = new Mutex(true, MutexName + lockSuffix, out bool createdNew);
        if (!createdNew)
        {
            try { using var ev = EventWaitHandle.OpenExisting(ShowEventName); ev.Set(); } catch { }
            return;
        }
        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName + lockSuffix);

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Error("UI", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Error("Domain", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Error("Task", e.Exception); e.SetObserved(); };

        SetCurrentProcessExplicitAppUserModelID(AppId);   // نفس المعرّف في اختصارات المثبّت (لا تتكرر الأيقونة في شريط المهام)
        ApplicationConfiguration.Initialize();
        Theme.LoadFonts();

        if (!Database.TryInit())
        {
            MessageBox.Show("تعذّر فتح بيانات التطبيق. جرّب إعادة تشغيل الجهاز أو إعادة تثبيت البرنامج.",
                "ثغر", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            return;
        }
        Settings.Load();
#if DEBUG
        if (args.Length == 2 && args[0] == "--snap") { UiSnapshot.Run(args[1]); return; }
#endif

        // عند التشغيل مع ويندوز يبدأ مخفياً في الـ Tray
        bool startHidden = args.Contains("--tray");
        var ctx = new TrayContext(startHidden);
        var ui = SynchronizationContext.Current;
        System.Diagnostics.Debug.Assert(ui != null, "TrayContext يجب أن ينشئ عنصر واجهة قبل هذا السطر");
        ThreadPool.RegisterWaitForSingleObject(showEvent, (_, _) => ui.Post(_ => ctx.ShowMain(), null), null, -1, false);
        Application.Run(ctx);
    }
}

/// <summary>سجل أخطاء محلي صغير (لا يتجاوز ١ ميجابايت) — لا تظهر تفاصيل تقنية للمستخدم أبداً</summary>
static class Log
{
    static readonly string FilePath = Path.Combine(Database.DataDir, "error.log");
    static readonly object Lock = new();

    public static void Error(string where, Exception ex)
    {
        try
        {
            lock (Lock)
            {
                Directory.CreateDirectory(Database.DataDir);
                var fi = new FileInfo(FilePath);
                if (fi.Exists && fi.Length > 1_000_000) File.Move(FilePath, FilePath + ".old", true);
                File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {where}: {ex}\r\n\r\n");
            }
        }
        catch { /* السجل نفسه لا يجب أن يُسقط التطبيق */ }
    }
}
