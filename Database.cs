using Microsoft.Data.Sqlite;

namespace Thaghr;

public record Item(int Id, string Category, string Title, string Body, string Source);
public record StoryRow(string Section, int Ord, string Grp, string Title, string Subtitle, string Body, string Source);

/// <summary>قاعدة SQLite محلية: تُنشأ وتُملأ تلقائياً عند أول تشغيل، ثم يعمل التطبيق بدون إنترنت تماماً</summary>
public static class Database
{
    public const string Adhkar = "adhkar";
    public const string Battles = "battles";
    public const string Prophets = "prophets";
    public const string Seerah = "seerah";
    public const string Companion = "companion";
    public const string Kids = "kids";
    public const string Reminder = "reminder";

    static string _connStr;
    /// <summary>يتغير مع كل بناء جديد ومع كل حزمة تصحيح، فيُعاد نسخ المحتوى تلقائياً</summary>
    static string ContentVersion => "9:" + typeof(Database).Assembly.ManifestModule.ModuleVersionId.ToString("N") + ":" + CorrectionPacks.Signature();

    /// <summary>إعادة تعبئة المحتوى الآن (بعد تثبيت حزمة تصحيح أو إزالتها)</summary>
    public static void ReloadContent()
    {
        SetSetting("content_version", "");
        Init();
    }

    /// <summary>بيانات المستخدم (الإعدادات والتقدم والمفضلة) في مجلد المستخدم القابل للكتابة، لا في Program Files</summary>
    /// <summary>قابل للتغيير للاختبارات فقط (مجلد مؤقت بدلاً من بيانات المستخدم الحقيقية)</summary>
    public static string DataDir { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Thaghr");
    static string DbPath => Path.Combine(DataDir, "thaghr.db");
    static readonly string OldDbPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GundiBatout", "gundi.db");

    /// <summary>نقل بيانات الإصدار القديم (%APPDATA%\GundiBatout) مرة واحدة؛ النسخة القديمة تبقى كما هي احتياطاً</summary>
    static void MigrateOldData()
    {
        try
        {
            if (File.Exists(DbPath) || !File.Exists(OldDbPath)) return;
            Directory.CreateDirectory(DataDir);
            File.Copy(OldDbPath, DbPath);
        }
        catch (Exception ex) { Log.Error("Migrate", ex); }
    }

    /// <summary>يفتح القاعدة؛ لو كان الملف تالفاً فعلاً يُنقل جانباً (thaghr.db.corrupt-التاريخ) ويُعاد إنشاؤه من المحتوى المدمج</summary>
    public static bool TryInit()
    {
        MigrateOldData();
        try { Init(); return true; }
        // BUSY / LOCKED / IOERR / FULL / CANTOPEN مؤقتة، والأخطاء غير SQLite (المحتوى) ليست من الملف: لا نمس بيانات المستخدم
        catch (SqliteException ex) when (ex.SqliteErrorCode is not (5 or 6 or 10 or 13 or 14)) { Log.Error("DB broken", ex); }
        catch (Exception ex) { Log.Error("DB init", ex); return false; }
        try
        {
            SqliteConnection.ClearAllPools();
            // اسم بالتاريخ حتى لا تُمسح نسخة تالفة سابقة قد تكون فيها بيانات قابلة للإنقاذ
            if (File.Exists(DbPath)) File.Move(DbPath, DbPath + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture));
            Init();
            return true;
        }
        catch (Exception ex) { Log.Error("DB re-init", ex); return false; }
    }

    static void Init()
    {
        _searchIdx = default;   // المحتوى قد يتغير (تحديث أو حزمة تصحيح)
        Directory.CreateDirectory(DataDir);
        _connStr = new SqliteConnectionStringBuilder { DataSource = DbPath }.ToString();

        Exec(@"CREATE TABLE IF NOT EXISTS items(
                 id INTEGER PRIMARY KEY AUTOINCREMENT,
                 category TEXT NOT NULL,
                 sub TEXT,
                 title TEXT NOT NULL,
                 body TEXT NOT NULL,
                 source TEXT);
               CREATE INDEX IF NOT EXISTS ix_items_cat ON items(category);
               CREATE TABLE IF NOT EXISTS settings(k TEXT PRIMARY KEY, v TEXT);
               CREATE TABLE IF NOT EXISTS stories(
                 section TEXT NOT NULL,
                 ord INTEGER NOT NULL,
                 grp TEXT,
                 title TEXT NOT NULL,
                 subtitle TEXT,
                 body TEXT NOT NULL,
                 source TEXT,
                 PRIMARY KEY(section, ord));
               CREATE TABLE IF NOT EXISTS progress(
                 section TEXT NOT NULL,
                 ord INTEGER NOT NULL,
                 PRIMARY KEY(section, ord));
               CREATE TABLE IF NOT EXISTS favorites(
                 section TEXT NOT NULL,
                 ord INTEGER NOT NULL,
                 PRIMARY KEY(section, ord));
               CREATE TABLE IF NOT EXISTS reading(
                 section TEXT NOT NULL,
                 ord INTEGER NOT NULL,
                 pos REAL NOT NULL DEFAULT 0,
                 maxpct REAL NOT NULL DEFAULT 0,
                 PRIMARY KEY(section, ord));
               CREATE TABLE IF NOT EXISTS tasbih_daily(day TEXT PRIMARY KEY, count INTEGER NOT NULL);
               CREATE TABLE IF NOT EXISTS reading_days(day TEXT PRIMARY KEY);
               CREATE TABLE IF NOT EXISTS quran_daily(day TEXT PRIMARY KEY, pages INTEGER NOT NULL);
               CREATE TABLE IF NOT EXISTS bookmarks(
                 id INTEGER PRIMARY KEY AUTOINCREMENT,
                 section TEXT NOT NULL,
                 ord INTEGER NOT NULL,
                 block INTEGER NOT NULL,
                 snippet TEXT NOT NULL,
                 created TEXT NOT NULL);
               DROP TABLE IF EXISTS prophet_stories;");

        // إعادة تعبئة المحتوى عند تغير النسخة فقط (التقدم في القراءة والإعدادات تبقى كما هي)
        if (GetSetting("content_version") != ContentVersion)
        {
            using var c = Open();
            using var tx = c.BeginTransaction();
            using (var del = c.CreateCommand())
            {
                del.Transaction = tx;
                // نحفظ العناوين القديمة لنعرف أي عنصر تغيّر محتواه في نفس الرقم
                del.CommandText = "DROP TABLE IF EXISTS temp.old_titles; " +
                                  "CREATE TEMP TABLE old_titles AS SELECT section, ord, title FROM stories " +
                                  "UNION ALL SELECT 'item', id, title FROM items; " +
                                  "DELETE FROM items; DELETE FROM stories;";
                del.ExecuteNonQuery();
            }
            int id = 0;   // أرقام ثابتة (لا AUTOINCREMENT) حتى تبقى المفضلة صحيحة بعد تحديث المحتوى
            foreach (var r in AllItemRows())
            {
                using var cmd = c.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO items(id,category,sub,title,body,source) VALUES($id,$c,$s,$t,$b,$src)";
                cmd.Parameters.AddWithValue("$id", ++id);
                cmd.Parameters.AddWithValue("$c", r.Category);
                cmd.Parameters.AddWithValue("$s", r.Sub ?? "");
                cmd.Parameters.AddWithValue("$t", r.Title);
                cmd.Parameters.AddWithValue("$b", r.Body);
                cmd.Parameters.AddWithValue("$src", r.Source ?? "");
                cmd.ExecuteNonQuery();
            }
            foreach (var s in StoryData.All())
            {
                using var cmd = c.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO stories(section,ord,grp,title,subtitle,body,source) VALUES($sec,$o,$g,$t,$s,$b,$src)";
                cmd.Parameters.AddWithValue("$sec", s.Section);
                cmd.Parameters.AddWithValue("$o", s.Ord);
                cmd.Parameters.AddWithValue("$g", s.Grp ?? "");
                cmd.Parameters.AddWithValue("$t", s.Title);
                cmd.Parameters.AddWithValue("$s", s.Subtitle ?? "");
                cmd.Parameters.AddWithValue("$b", s.Body);
                cmd.Parameters.AddWithValue("$src", s.Source ?? "");
                cmd.ExecuteNonQuery();
            }
            // التقدم والمفضلة مرتبطة برقم العنصر؛ إن صار الرقم لمحتوى آخر نمسحها لهذا العنصر فقط
            using (var clean = c.CreateCommand())
            {
                clean.Transaction = tx;
                const string stale = "SELECT o.section, o.ord FROM temp.old_titles o " +
                    "LEFT JOIN (SELECT section, ord, title FROM stories UNION ALL SELECT 'item', id, title FROM items) n " +
                    "ON n.section = o.section AND n.ord = o.ord WHERE n.title IS NULL OR n.title <> o.title";
                clean.CommandText = $"DELETE FROM progress WHERE (section, ord) IN ({stale}); " +
                                    $"DELETE FROM reading WHERE (section, ord) IN ({stale}); " +
                                    $"DELETE FROM favorites WHERE (section, ord) IN ({stale}); " +
                                    $"DELETE FROM bookmarks WHERE (section, ord) IN ({stale}); " +
                                    "DROP TABLE temp.old_titles;";
                clean.ExecuteNonQuery();
            }
            tx.Commit();
            SetSetting("content_version", ContentVersion);
        }
    }

    /// <summary>صفوف جدول items: الأذكار والأدعية ورسائل التذكير (القصص لها جدول مستقل stories)</summary>
    static IEnumerable<SeedRow> AllItemRows()
    {
        foreach (var r in SeedData.All())
        {
            if (r.Category is Battles or Seerah or Prophets) continue;           // انتقلت إلى stories
            if (r.Category == Adhkar && r.Sub == "dua") continue;                 // استُبدلت بالأدعية المصنفة في DuaData
            yield return r;
        }
        foreach (var r in DuaData.All()) yield return r;
    }

    static SqliteConnection Open()
    {
        var c = new SqliteConnection(_connStr);
        c.Open();
        return c;
    }

    static void Exec(string sql)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    public static string GetSetting(string key)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT v FROM settings WHERE k=$k";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() as string;
    }

    public static void SetSetting(string key, string value)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO settings(k,v) VALUES($k,$v) ON CONFLICT(k) DO UPDATE SET v=$v";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }

    /// <summary>حفظ عدة إعدادات في معاملة واحدة</summary>
    public static void SetSettings(IReadOnlyDictionary<string, string> kv)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        foreach (var (k, v) in kv)
        {
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO settings(k,v) VALUES($k,$v) ON CONFLICT(k) DO UPDATE SET v=$v";
            cmd.Parameters.AddWithValue("$k", k);
            cmd.Parameters.AddWithValue("$v", v ?? "");
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public static void DeleteSettings(IEnumerable<string> keys)
    {
        using var c = Open();
        foreach (var k in keys)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "DELETE FROM settings WHERE k=$k";
            cmd.Parameters.AddWithValue("$k", k);
            cmd.ExecuteNonQuery();
        }
    }

    static Item ReadItem(SqliteDataReader r) =>
        new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? "" : r.GetString(4));

    public static List<Item> GetItems(string category, string sub = null)
    {
        var list = new List<Item>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,category,title,body,source FROM items WHERE category=$c" +
                          (sub != null ? " AND sub=$s" : "") + " ORDER BY id";
        cmd.Parameters.AddWithValue("$c", category);
        if (sub != null) cmd.Parameters.AddWithValue("$s", sub);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadItem(r));
        return list;
    }

    /// <summary>الأدعية: تصنيفها مخزّن في العمود sub بالصيغة dua:اسم التصنيف</summary>
    public static List<Item> GetDuas(string categoryOrNull)
    {
        var list = new List<Item>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,category,title,body,source FROM items WHERE category=$c AND " +
                          (categoryOrNull == null ? "sub LIKE 'dua:%'" : "sub=$s") + " ORDER BY id";
        cmd.Parameters.AddWithValue("$c", Adhkar);
        if (categoryOrNull != null) cmd.Parameters.AddWithValue("$s", "dua:" + categoryOrNull);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadItem(r));
        return list;
    }

    public static List<string> DuaCategories()
    {
        var list = new List<string>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT sub FROM items WHERE category=$c AND sub LIKE 'dua:%' GROUP BY sub ORDER BY MIN(id)";
        cmd.Parameters.AddWithValue("$c", Adhkar);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0)[4..]);
        return list;
    }

    // ───────────── القصص والتقدم في القراءة ─────────────

    static StoryRow ReadStory(SqliteDataReader r) =>
        new(r.GetString(0), r.GetInt32(1), r.IsDBNull(2) ? "" : r.GetString(2), r.GetString(3),
            r.IsDBNull(4) ? "" : r.GetString(4), r.GetString(5), r.IsDBNull(6) ? "" : r.GetString(6));

    public static List<StoryRow> GetStories(string section)
    {
        var list = new List<StoryRow>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        // النص الكامل لا يُحمَّل هنا (قد يكون آلاف الكلمات)؛ يُقرأ عند فتح القصة فقط عبر GetBody
        cmd.CommandText = "SELECT section,ord,grp,title,subtitle,'',source FROM stories WHERE section=$s ORDER BY ord";
        cmd.Parameters.AddWithValue("$s", section);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadStory(r));
        return list;
    }

    public static string GetBody(string section, int ord)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT body FROM stories WHERE section=$s AND ord=$o";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$o", ord);
        return cmd.ExecuteScalar() as string ?? "";
    }

    /// <summary>دقائق القراءة لكل قصص القسم (تُحسب من النص المخزّن دون الاحتفاظ به في الذاكرة)</summary>
    public static Dictionary<int, int> ReadingMinutes(string section)
    {
        var d = new Dictionary<int, int>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ord, body FROM stories WHERE section=$s";
        cmd.Parameters.AddWithValue("$s", section);
        using var r = cmd.ExecuteReader();
        while (r.Read()) d[r.GetInt32(0)] = ArabicText.ReadingMinutes(r.GetString(1));
        return d;
    }

    public static Item GetItem(int id)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,category,title,body,source FROM items WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadItem(r) : null;
    }

    /// <summary>الأذكار والأدعية في المفضلة (القسم «item» في جدول المفضلة)</summary>
    public static List<Item> FavItems()
    {
        var list = new List<Item>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT i.id,i.category,i.title,i.body,i.source FROM items i JOIN favorites f ON f.section='item' AND f.ord=i.id ORDER BY i.id";
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadItem(r));
        return list;
    }

    // ───────────── موضع القراءة ونسبة الإكمال ─────────────

    public static (double Pos, double MaxPct) GetReading(string section, int ord)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT pos, maxpct FROM reading WHERE section=$s AND ord=$o";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$o", ord);
        using var r = cmd.ExecuteReader();
        return r.Read() ? (r.GetDouble(0), r.GetDouble(1)) : (0, 0);
    }

    public static Dictionary<int, double> CompletionMap(string section)
    {
        var d = new Dictionary<int, double>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ord, maxpct FROM reading WHERE section=$s";
        cmd.Parameters.AddWithValue("$s", section);
        using var r = cmd.ExecuteReader();
        while (r.Read()) d[r.GetInt32(0)] = r.GetDouble(1);
        return d;
    }

    /// <summary>pos = نسبة موضع التمرير (٠–١)؛ الإكمال يبقى أعلى نسبة وصل إليها القارئ</summary>
    public static void SaveReading(string section, int ord, double pos)
    {
        pos = Math.Clamp(pos, 0, 1);
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO reading(section,ord,pos,maxpct) VALUES($s,$o,$p,$p) " +
                          "ON CONFLICT(section,ord) DO UPDATE SET pos=$p, maxpct=MAX(maxpct,$p)";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$o", ord);
        cmd.Parameters.AddWithValue("$p", pos);
        cmd.ExecuteNonQuery();
        using var day = c.CreateCommand();
        day.CommandText = "INSERT OR IGNORE INTO reading_days(day) VALUES($d)";
        day.Parameters.AddWithValue("$d", Day(DateTime.Today));
        day.ExecuteNonQuery();
    }

    /// <summary>أيام القراءة المتتالية حتى اليوم (أو حتى الأمس إن لم تقرأ اليوم بعد)</summary>
    public static int ReadingStreak()
    {
        var days = new HashSet<string>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT day FROM reading_days WHERE day >= $from";
            cmd.Parameters.AddWithValue("$from", Day(DateTime.Today.AddDays(-365)));
            using var r = cmd.ExecuteReader();
            while (r.Read()) days.Add(r.GetString(0));
        }
        var history = Enumerable.Range(0, 366).Select(i => days.Contains(Day(DateTime.Today.AddDays(i - 365))) ? 1 : 0).ToArray();
        return Streak(history, 1);
    }

    // ───────────── السبحة اليومية ─────────────

    static string Day(DateTime d) => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public static void AddTasbih(int n)
    {
        if (n <= 0) return;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO tasbih_daily(day,count) VALUES($d,$n) ON CONFLICT(day) DO UPDATE SET count=count+$n";
        cmd.Parameters.AddWithValue("$d", Day(DateTime.Today));
        cmd.Parameters.AddWithValue("$n", n);
        cmd.ExecuteNonQuery();
    }

    /// <summary>عدد التسبيحات لآخر n يوماً (الأقدم أولاً، واليوم آخرها)</summary>
    public static int[] TasbihHistory(int days)
    {
        var map = new Dictionary<string, int>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT day,count FROM tasbih_daily WHERE day >= $from";
            cmd.Parameters.AddWithValue("$from", Day(DateTime.Today.AddDays(1 - days)));
            using var r = cmd.ExecuteReader();
            while (r.Read()) map[r.GetString(0)] = r.GetInt32(1);
        }
        return Enumerable.Range(0, days).Select(i => map.GetValueOrDefault(Day(DateTime.Today.AddDays(i - days + 1)))).ToArray();
    }

    /// <summary>الأيام المتتالية التي بلغ فيها الهدف (حتى اليوم، أو حتى الأمس إن لم يكتمل اليوم بعد)</summary>
    public static int TasbihStreak(int goal) => Streak(TasbihHistory(366), goal);

    public static int Streak(int[] history, int goal)
    {
        int i = history.Length - 1, streak = 0;
        if (i >= 0 && history[i] < goal) i--;
        for (; i >= 0 && history[i] >= goal; i--) streak++;
        return streak;
    }

    // ───────────── ورد القرآن (من المصحف الورقي أو أي مصحف، البرنامج يسجّل عدد الصفحات فقط) ─────────────

    public const int MushafPages = 604;   // مصحف المدينة

    public static void AddQuranPages(int n)
    {
        if (n <= 0) return;
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO quran_daily(day,pages) VALUES($d,$n) ON CONFLICT(day) DO UPDATE SET pages=pages+$n";
        cmd.Parameters.AddWithValue("$d", Day(DateTime.Today));
        cmd.Parameters.AddWithValue("$n", n);
        cmd.ExecuteNonQuery();
    }

    /// <summary>صفحات آخر n يوماً (الأقدم أولاً، واليوم آخرها)</summary>
    public static int[] QuranHistory(int days)
    {
        var map = new Dictionary<string, int>();
        using (var c = Open())
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT day,pages FROM quran_daily WHERE day >= $from";
            cmd.Parameters.AddWithValue("$from", Day(DateTime.Today.AddDays(1 - days)));
            using var r = cmd.ExecuteReader();
            while (r.Read()) map[r.GetString(0)] = r.GetInt32(1);
        }
        return Enumerable.Range(0, days).Select(i => map.GetValueOrDefault(Day(DateTime.Today.AddDays(i - days + 1)))).ToArray();
    }

    /// <summary>كل الصفحات المسجّلة منذ البداية (الختمات = ÷٦٠٤)</summary>
    public static int QuranTotal()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(pages),0) FROM quran_daily";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // ───────────── النسخ الاحتياطي ─────────────

    /// <summary>جداول بيانات المستخدم وأعمدتها (أسماء ثابتة، لا مدخلات مستخدم في SQL)</summary>
    static readonly Dictionary<string, string[]> BackupColumns = new()
    {
        ["settings"] = new[] { "k", "v" }, ["progress"] = new[] { "section", "ord" }, ["favorites"] = new[] { "section", "ord" },
        ["reading"] = new[] { "section", "ord", "pos", "maxpct" }, ["tasbih_daily"] = new[] { "day", "count" }, ["reading_days"] = new[] { "day" }, ["quran_daily"] = new[] { "day", "pages" },
        ["bookmarks"] = new[] { "id", "section", "ord", "block", "snippet", "created" },
    };

    /// <summary>كل بيانات المستخدم في ملف JSON واحد (المحتوى الديني لا يُنسخ لأنه داخل البرنامج)</summary>
    public static void Export(string path)
    {
        var data = new Dictionary<string, List<Dictionary<string, object>>>();
        using var c = Open();
        foreach (var (table, cols) in BackupColumns)
        {
            var rows = new List<Dictionary<string, object>>();
            using var cmd = c.CreateCommand();
            cmd.CommandText = $"SELECT {string.Join(",", cols)} FROM {table}";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (table == "settings" && r.GetString(0) == "content_version") continue;
                var row = new Dictionary<string, object>();
                for (int i = 0; i < cols.Length; i++) row[cols[i]] = r.IsDBNull(i) ? null : r.GetValue(i);
                rows.Add(row);
            }
            data[table] = rows;
        }
        var json = System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object> { ["app"] = "Thaghr", ["version"] = 1, ["data"] = data },
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        File.WriteAllText(path, json);
    }

    /// <summary>استعادة نسخة احتياطية: يتحقق من الملف، ثم يستبدل بيانات المستخدم في معاملة واحدة (كل شيء أو لا شيء)</summary>
    public static void Import(string path)
    {
        if (new FileInfo(path).Length > 20_000_000) throw new InvalidDataException("الملف كبير جداً");
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;
        if (root.ValueKind != System.Text.Json.JsonValueKind.Object || !root.TryGetProperty("app", out var app) ||
            app.ValueKind != System.Text.Json.JsonValueKind.String || app.GetString() != "Thaghr" ||
            !root.TryGetProperty("data", out var data) || data.ValueKind != System.Text.Json.JsonValueKind.Object)
            throw new InvalidDataException("ليس ملف نسخة احتياطية لثغر");
        using var c = Open();
        using var tx = c.BeginTransaction();
        foreach (var (table, cols) in BackupColumns)
        {
            if (!data.TryGetProperty(table, out var rows) || rows.ValueKind != System.Text.Json.JsonValueKind.Array) continue;
            using (var del = c.CreateCommand())
            {
                del.Transaction = tx;
                del.CommandText = $"DELETE FROM {table}" + (table == "settings" ? " WHERE k<>'content_version'" : "");
                del.ExecuteNonQuery();
            }
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != System.Text.Json.JsonValueKind.Object) continue;
                if (table == "settings" && row.TryGetProperty("k", out var k) && k.ValueKind == System.Text.Json.JsonValueKind.String && k.GetString() == "content_version") continue;
                using var cmd = c.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = $"INSERT OR REPLACE INTO {table}({string.Join(",", cols)}) VALUES({string.Join(",", cols.Select(x => "$" + x))})";
                foreach (var col in cols)
                {
                    object v = row.TryGetProperty(col, out var e) ? e.ValueKind switch
                    {
                        System.Text.Json.JsonValueKind.Number => e.TryGetInt64(out var l) ? l : e.GetDouble(),
                        System.Text.Json.JsonValueKind.String => e.GetString(),
                        _ => null,
                    } : null;
                    cmd.Parameters.AddWithValue("$" + col, v ?? DBNull.Value);
                }
                cmd.ExecuteNonQuery();   // صف ناقص (NOT NULL) يرمي خطأ فتُلغى المعاملة كلها
            }
        }
        tx.Commit();
    }

    public static HashSet<int> ReadSet(string section)
    {
        var set = new HashSet<int>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ord FROM progress WHERE section=$s";
        cmd.Parameters.AddWithValue("$s", section);
        using var r = cmd.ExecuteReader();
        while (r.Read()) set.Add(r.GetInt32(0));
        return set;
    }

    public static void MarkRead(string section, int ord)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO progress(section,ord) VALUES($s,$o)";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$o", ord);
        cmd.ExecuteNonQuery();
    }

    public static void Unmark(string section, int ord)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM progress WHERE section=$s AND ord=$o";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$o", ord);
        cmd.ExecuteNonQuery();
    }

    /// <summary>تصفير علامات «مقروء» لقسم واحد فقط</summary>
    public static void ClearProgress(string section)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM progress WHERE section=$s; DELETE FROM settings WHERE k=$k;";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$k", "last_" + section);
        cmd.ExecuteNonQuery();
    }

    // ───────────── المفضلة ─────────────

    public static HashSet<int> FavSet(string section)
    {
        var set = new HashSet<int>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ord FROM favorites WHERE section=$s";
        cmd.Parameters.AddWithValue("$s", section);
        using var r = cmd.ExecuteReader();
        while (r.Read()) set.Add(r.GetInt32(0));
        return set;
    }

    public static bool IsFav(string section, int ord) => FavSet(section).Contains(ord);

    public static void SetFav(string section, int ord, bool on)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = on ? "INSERT OR IGNORE INTO favorites(section,ord) VALUES($s,$o)"
                             : "DELETE FROM favorites WHERE section=$s AND ord=$o";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$o", ord);
        cmd.ExecuteNonQuery();
    }

    public static void ClearFavorites() => Exec("DELETE FROM favorites; DELETE FROM bookmarks;");

    // ───────────── علامات الفقرات ─────────────

    public record Bookmark(int Id, string Section, int Ord, int Block, string Snippet, string StoryTitle);

    /// <summary>snippet = بداية نص الفقرة؛ يُستعمل لإيجادها حتى لو تغيّر ترتيب الفقرات بعد تحديث المحتوى</summary>
    public static void AddBookmark(string section, int ord, int block, string snippet)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO bookmarks(section,ord,block,snippet,created) VALUES($s,$o,$b,$t,$d)";
        cmd.Parameters.AddWithValue("$s", section);
        cmd.Parameters.AddWithValue("$o", ord);
        cmd.Parameters.AddWithValue("$b", block);
        cmd.Parameters.AddWithValue("$t", snippet.Length > 160 ? snippet[..160] : snippet);
        cmd.Parameters.AddWithValue("$d", DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        cmd.ExecuteNonQuery();
    }

    public static void RemoveBookmark(int id)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM bookmarks WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>علامات قصة واحدة، أو كل العلامات (الأحدث أولاً) إذا كان section = null</summary>
    public static List<Bookmark> Bookmarks(string section = null, int ord = 0)
    {
        var list = new List<Bookmark>();
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT b.id,b.section,b.ord,b.block,b.snippet,COALESCE(s.title,'') FROM bookmarks b " +
                          "LEFT JOIN stories s ON s.section=b.section AND s.ord=b.ord" +
                          (section != null ? " WHERE b.section=$s AND b.ord=$o ORDER BY b.block" : " ORDER BY b.id DESC");
        if (section != null) { cmd.Parameters.AddWithValue("$s", section); cmd.Parameters.AddWithValue("$o", ord); }
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new Bookmark(r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3), r.GetString(4), r.GetString(5)));
        return list;
    }

    /// <summary>تصفير كل علامات «مقروء» وآخر موضع قراءة</summary>
    public static void ClearProgress()
    {
        Exec("DELETE FROM progress; DELETE FROM settings WHERE k LIKE 'last_%';");
    }

    public static int LastOrd(string section) =>
        int.TryParse(GetSetting("last_" + section), out var v) ? v : -1;

    public static void SetLastOrd(string section, int ord) => SetSetting("last_" + section, ord.ToString());

    // ───────────── البحث ─────────────

    /// <summary>إزالة التشكيل وتوحيد الألف والياء والهاء ليصبح البحث متسامحاً</summary>
    public static string Normalize(string s) => ArabicText.Normalize(s);

    /// <summary>بحث في الأذكار والأدعية والقصص (ما عدا رسائل التذكير)</summary>
    /// <summary>نصوص البحث مطبّعة مرة واحدة (بدلاً من تطبيع كل المحتوى مع كل حرف يُكتب)</summary>
    static (List<(Item It, string Norm)> Items, List<(StoryRow S, string Norm)> Stories) _searchIdx;

    static (List<(Item It, string Norm)>, List<(StoryRow S, string Norm)>) SearchIndex()
    {
        if (_searchIdx.Items != null) return _searchIdx;
        var items = new List<(Item, string)>();
        var stories = new List<(StoryRow, string)>();
        using var c = Open();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id,category,title,body,source FROM items WHERE category<>$r ORDER BY id";
            cmd.Parameters.AddWithValue("$r", Reminder);
            using var r = cmd.ExecuteReader();
            while (r.Read()) { var it = ReadItem(r); items.Add((it, Normalize(it.Title) + "\n" + Normalize(it.Body))); }
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT section,ord,grp,title,subtitle,body,source FROM stories ORDER BY section,ord";
            using var r = cmd.ExecuteReader();
            while (r.Read()) { var s = ReadStory(r); stories.Add((s, Normalize(s.Title + " " + s.Subtitle + " " + s.Body))); }
        }
        return _searchIdx = (items, stories);
    }

    public static List<Item> Search(string query)
    {
        string q = Normalize(query).Trim();
        var result = new List<Item>();
        if (q.Length < 2) return result;
        var (items, stories) = SearchIndex();
        foreach (var (it, norm) in items)
            if (norm.Contains(q)) result.Add(it);
        foreach (var (s, norm) in stories)
        {
            if (!norm.Contains(q)) continue;
            // المقتطف = الفقرة التي وُجدت فيها الكلمات (أو بداية القصة إن كان التطابق في العنوان فقط)
            var lines = s.Body.Split('\n').Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("المصادر:") && !l.StartsWith("مصادر الفصل:")).ToList();
            string snippet = lines.FirstOrDefault(l => Normalize(l).Contains(q))?.TrimStart('#', ' ')
                             ?? string.Join(" ", lines.Where(l => !l.StartsWith("#")).Take(2));
            if (snippet.Length > 420) snippet = snippet[..420] + "…";
            result.Add(new Item(-s.Ord, s.Section, s.Title, snippet, "اضغط لفتح القصة عند هذا الموضع ←"));
        }
        return result;
    }

    /// <summary>تذكير عشوائي من الفئات المختارة: reminder (رسائل قصيرة)، adhkar (الأذكار)، dua (الأدعية)</summary>
    public static Item RandomReminder(int? exceptId = null, ICollection<string> cats = null)
    {
        cats ??= new[] { "reminder" };
        var where = new List<string>();   // شروط ثابتة فقط، لا نص من المستخدم
        if (cats.Contains("reminder")) where.Add("category='reminder'");
        if (cats.Contains("adhkar")) where.Add("(category='adhkar' AND sub NOT LIKE 'dua%' AND length(body) < 400)");
        if (cats.Contains("dua")) where.Add("(category='adhkar' AND sub LIKE 'dua:%' AND length(body) < 400)");
        if (where.Count == 0) where.Add("category='reminder'");
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,category,title,body,source FROM items WHERE (" + string.Join(" OR ", where) + ") " +
                          (exceptId.HasValue ? "AND id<>$id " : "") + "ORDER BY RANDOM() LIMIT 1";
        if (exceptId.HasValue) cmd.Parameters.AddWithValue("$id", exceptId.Value);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadItem(r) : null;
    }
}
