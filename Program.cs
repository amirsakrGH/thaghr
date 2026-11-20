namespace GundiBatout;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // نسخة واحدة فقط من التطبيق
        using var mutex = new Mutex(true, "GundiBatout_SingleInstance", out bool createdNew);
        if (!createdNew) return;

        ApplicationConfiguration.Initialize();

        Database.Init();
        Settings.Load();

        // عند التشغيل مع ويندوز يبدأ مخفياً في الـ Tray
        bool startHidden = args.Contains("--tray");
        Application.Run(new TrayContext(startHidden));
    }
}
