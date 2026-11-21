using System.Globalization;

namespace Thaghr;

/// <summary>
/// خطة القراءة: قصة واحدة كل N يوم من قصص الأنبياء أو السيرة أو كليهما، بالترتيب.
/// «المقروءة» = عليها علامة «مقروء» أو قُرئ منها ٩٥٪ على الأقل.
/// </summary>
public static class ReadingPlan
{
    public record Status(int Total, int Done, int Expected, StoryRow Next, DateTime NextDue);

    /// <summary>كم قصة يُفترض أن تكون انتهت بعد مرور «days» يوماً، بقصة كل «every» يوم</summary>
    public static int ExpectedDone(int days, int every, int total) => Math.Clamp(Math.Max(0, days) / Math.Max(1, every), 0, total);

    /// <summary>موعد إنهاء القصة رقم (done+1): نهاية فترتها في الخطة</summary>
    public static DateTime DueDate(DateTime start, int done, int every) => start.Date.AddDays((done + 1) * Math.Max(1, every));

    public static DateTime Start =>
        DateTime.TryParseExact(Settings.PlanStart, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : DateTime.Today;

    public static string TodayText() => DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>قصص الخطة بالترتيب (بطاقة النبي ﷺ تفتح السيرة فلا تدخل، ومواقف السيرة القصيرة خارج الخطة)</summary>
    public static List<StoryRow> Stories()
    {
        var list = new List<StoryRow>();
        if (Settings.PlanScope is "prophets" or "both")
            list.AddRange(Database.GetStories(Database.Prophets).Where(s => s.Title != "محمد"));
        if (Settings.PlanScope is "seerah" or "both")
            list.AddRange(Database.GetStories(Database.Seerah).Where(s => s.Ord < 100));
        return list;
    }

    public static Status Get()
    {
        var stories = Stories();
        var doneSets = stories.Select(s => s.Section).Distinct()
            .ToDictionary(sec => sec, sec => (Read: Database.ReadSet(sec), Pct: Database.CompletionMap(sec)));
        bool IsDone(StoryRow s) => doneSets[s.Section].Read.Contains(s.Ord) || doneSets[s.Section].Pct.GetValueOrDefault(s.Ord) >= 0.95;
        int done = stories.Count(IsDone);
        int days = (int)(DateTime.Today - Start.Date).TotalDays;
        return new Status(stories.Count, done, ExpectedDone(days, Settings.PlanEveryDays, stories.Count),
            stories.FirstOrDefault(s => !IsDone(s)), DueDate(Start, done, Settings.PlanEveryDays));
    }

    /// <summary>يوم تذكير؟ (بداية كل فترة جديدة في الخطة)</summary>
    public static bool IsReminderDay(DateTime day) =>
        day.Date >= Start.Date && (int)(day.Date - Start.Date).TotalDays % Math.Max(1, Settings.PlanEveryDays) == 0;

    /// <summary>بقصة واحدة / بقصتين / بـ٣ قصص (الرقم ١ وحده يشبه حرف الألف)</summary>
    static string Count(int n) => n switch { 1 => "بقصة واحدة", 2 => "بقصتين", <= 10 => $"بـ{ArabicText.Num(n)} قصص", _ => $"بـ{ArabicText.Num(n)} قصة" };

    public static string PaceText(Status st)
    {
        int diff = st.Done - st.Expected;
        if (st.Next == null) return "أتممت الخطة كلها، بارك الله فيك ✓";
        if (diff > 0) return "متقدّم على الخطة " + Count(diff);
        if (diff < 0) return "متأخر عن الخطة " + Count(-diff) + "، لا بأس، أكمل بهدوء";
        return "على الموعد تماماً";
    }
}
