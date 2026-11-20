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
    public const string Reminder = "reminder";

    static string _connStr;
    const int ContentVersion = 6;

    /// <summary>بيانات المستخدم (الإعدادات والتقدم والمفضلة) في مجلد المستخدم القابل للكتابة، لا في Program Files</summary>
    public static readonly string DataDir =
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

    /// <summary>يفتح القاعدة؛ لو كان الملف تالفاً يُنقل جانباً (thaghr.db.corrupt) ويُعاد إنشاؤه من المحتوى المدمج</summary>
    public static bool TryInit()
    {
        MigrateOldData();
        try { Init(); return true; }
        catch (Exception ex) { Log.Error("DB init", ex); }
        try
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(DbPath)) File.Move(DbPath, DbPath + ".corrupt", true);
            Init();
            return true;
        }
        catch (Exception ex) { Log.Error("DB re-init", ex); return false; }
    }

    static void Init()
    {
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
               DROP TABLE IF EXISTS prophet_stories;");

        // إعادة تعبئة المحتوى عند تغير النسخة فقط (التقدم في القراءة والإعدادات تبقى كما هي)
        if (GetSetting("content_version") != ContentVersion.ToString())
        {
            using var c = Open();
            using var tx = c.BeginTransaction();
            using (var del = c.CreateCommand())
            {
                del.Transaction = tx;
                del.CommandText = "DELETE FROM items; DELETE FROM stories;";
                del.ExecuteNonQuery();
            }
            foreach (var r in AllItemRows())
            {
                using var cmd = c.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO items(category,sub,title,body,source) VALUES($c,$s,$t,$b,$src)";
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
            tx.Commit();
            SetSetting("content_version", ContentVersion.ToString());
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
        cmd.CommandText = "SELECT section,ord,grp,title,subtitle,body,source FROM stories WHERE section=$s ORDER BY ord";
        cmd.Parameters.AddWithValue("$s", section);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadStory(r));
        return list;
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

    public static void ClearFavorites() => Exec("DELETE FROM favorites;");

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
    public static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (char ch in s)
        {
            if ((ch >= '\u064B' && ch <= '\u065F') || ch == '\u0670' || ch == '\u0640' || (ch >= '\u06D6' && ch <= '\u06ED')) continue;
            sb.Append(ch switch { '\u0623' or '\u0625' or '\u0622' or '\u0671' => '\u0627', '\u0649' => '\u064A', '\u0629' => '\u0647', _ => char.ToLowerInvariant(ch) });
        }
        return sb.ToString();
    }

    /// <summary>بحث في الأذكار والأدعية والقصص (ما عدا رسائل التذكير)</summary>
    public static List<Item> Search(string query)
    {
        string q = Normalize(query).Trim();
        var result = new List<Item>();
        if (q.Length < 2) return result;
        using var c = Open();
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT id,category,title,body,source FROM items WHERE category<>$r ORDER BY id";
            cmd.Parameters.AddWithValue("$r", Reminder);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                string title = r.GetString(2), body = r.GetString(3);
                if (Normalize(title).Contains(q) || Normalize(body).Contains(q))
                    result.Add(ReadItem(r));
            }
        }
        using (var cmd = c.CreateCommand())
        {
            cmd.CommandText = "SELECT section,ord,grp,title,subtitle,body,source FROM stories ORDER BY section,ord";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var s = ReadStory(r);
                if (!Normalize(s.Title + " " + s.Subtitle + " " + s.Body).Contains(q)) continue;
                string snippet = string.Join(" ", s.Body.Split('\n').Where(l => !l.StartsWith("## ") && l.Trim().Length > 0).Take(2));
                if (snippet.Length > 420) snippet = snippet[..420] + "…";
                result.Add(new Item(-s.Ord, s.Section, s.Title, snippet, s.Source.Trim('[', ']')));
            }
        }
        return result;
    }

    public static Item RandomReminder(int? exceptId = null)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,category,title,body,source FROM items WHERE category=$c " +
                          (exceptId.HasValue ? "AND id<>$id " : "") + "ORDER BY RANDOM() LIMIT 1";
        cmd.Parameters.AddWithValue("$c", Reminder);
        if (exceptId.HasValue) cmd.Parameters.AddWithValue("$id", exceptId.Value);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadItem(r) : null;
    }
}
