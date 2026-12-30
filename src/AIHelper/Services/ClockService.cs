namespace AIHelper.Services;

/// <summary>
/// 工作钟计算：下班倒计时 / 休息日 / 发薪日 / 今日·周·月已赚（扣午休）。
/// </summary>
public static class ClockService
{
    public enum Phase { RestDay, BeforeWork, Working, Lunch, AfterWork }

    public readonly record struct Snapshot(
        Phase Phase,
        string Caption,
        string TimeText,
        float Progress,
        string RestDays,
        string PaydayDays,
        string TodayEarned,
        string WeekEarned,
        string MonthEarned);

    public static Snapshot Compute(ClockConfig cfg, DateTime? at = null)
    {
        var now = at ?? DateTime.Now;
        var phase = GetPhase(cfg, now);
        string caption = phase switch
        {
            Phase.RestDay => "今天休息",
            Phase.AfterWork => "已经下班",
            Phase.Lunch => "午休中",
            Phase.BeforeWork => "距离下班还有",
            _ => "距离下班还有",
        };
        string time = phase switch
        {
            Phase.RestDay => "今天休息",
            Phase.AfterWork => "已下班",
            _ => FormatHms(ParseOnDate(now.Date, cfg.workEnd) - now),
        };

        return new Snapshot(
            phase,
            caption,
            time,
            GetProgress(cfg, now),
            FormatRestDays(cfg, now),
            GetPaydayDays(cfg, now).ToString(),
            FormatMoney(GetTodayEarned(cfg, now)),
            FormatMoney(GetRangeEarned(cfg, WeekMonday(now), now)),
            FormatMoney(GetRangeEarned(cfg, new DateTime(now.Year, now.Month, 1), now)));
    }

    public static bool IsWorkDay(ClockConfig cfg, DateTime date)
    {
        var name = date.DayOfWeek switch
        {
            DayOfWeek.Monday => "周一",
            DayOfWeek.Tuesday => "周二",
            DayOfWeek.Wednesday => "周三",
            DayOfWeek.Thursday => "周四",
            DayOfWeek.Friday => "周五",
            DayOfWeek.Saturday => "周六",
            _ => "周日"
        };
        return cfg.workDays != null && cfg.workDays.Contains(name);
    }

    public static Phase GetPhase(ClockConfig cfg, DateTime now)
    {
        if (!IsWorkDay(cfg, now.Date)) return Phase.RestDay;
        var start = ParseOnDate(now.Date, cfg.workStart);
        var end = ParseOnDate(now.Date, cfg.workEnd);
        if (end <= start) return Phase.AfterWork;
        if (now < start) return Phase.BeforeWork;
        if (now >= end) return Phase.AfterWork;
        if (TryLunch(cfg, now.Date, out var ls, out var le) && now >= ls && now < le)
            return Phase.Lunch;
        return Phase.Working;
    }

    /// <summary>当天计薪工时（上下班区间扣掉与午休的交集）。</summary>
    public static TimeSpan PaidDuration(ClockConfig cfg)
    {
        var day = DateTime.Today;
        var start = ParseOnDate(day, cfg.workStart);
        var end = ParseOnDate(day, cfg.workEnd);
        var total = end - start;
        if (total <= TimeSpan.Zero) return TimeSpan.Zero;
        if (TryLunch(cfg, day, out var ls, out var le))
        {
            var a = ls < start ? start : ls;
            var b = le > end ? end : le;
            if (b > a) total -= b - a;
        }
        return total < TimeSpan.Zero ? TimeSpan.Zero : total;
    }

    public static TimeSpan PaidWorked(ClockConfig cfg, DateTime now)
    {
        if (!IsWorkDay(cfg, now.Date)) return TimeSpan.Zero;
        var start = ParseOnDate(now.Date, cfg.workStart);
        var end = ParseOnDate(now.Date, cfg.workEnd);
        if (end <= start) return TimeSpan.Zero;
        if (now <= start) return TimeSpan.Zero;
        var t = now >= end ? end : now;
        var worked = t - start;
        if (TryLunch(cfg, now.Date, out var ls, out var le))
        {
            var a = ls < start ? start : ls;
            var b = le > end ? end : le;
            if (b > a)
            {
                if (t <= a) { /* 午休前 */ }
                else if (t >= b) worked -= b - a;
                else worked -= t - a;
            }
        }
        return worked < TimeSpan.Zero ? TimeSpan.Zero : worked;
    }

    public static float GetProgress(ClockConfig cfg, DateTime now)
    {
        if (!IsWorkDay(cfg, now.Date)) return 0f;
        var total = PaidDuration(cfg).TotalSeconds;
        if (total <= 0) return 0f;
        var done = PaidWorked(cfg, now).TotalSeconds;
        return (float)Math.Clamp(done / total, 0, 1);
    }

    public static double GetTodayEarned(ClockConfig cfg, DateTime now)
    {
        if (!IsWorkDay(cfg, now.Date)) return 0;
        var total = PaidDuration(cfg).TotalSeconds;
        if (total <= 0) return 0;
        var done = PaidWorked(cfg, now).TotalSeconds;
        if (done <= 0) return 0;
        if (done >= total) return cfg.dailyIncome;
        return cfg.dailyIncome * done / total;
    }

    /// <summary>从 fromDate（含）到 now 的已赚：已过工作日全额，当天按进度。</summary>
    public static double GetRangeEarned(ClockConfig cfg, DateTime fromDate, DateTime now)
    {
        var from = fromDate.Date;
        var today = now.Date;
        if (today < from) return 0;
        double sum = 0;
        for (var d = from; d < today; d = d.AddDays(1))
        {
            if (IsWorkDay(cfg, d)) sum += cfg.dailyIncome;
        }
        if (IsWorkDay(cfg, today)) sum += GetTodayEarned(cfg, now);
        return sum;
    }

    public static int GetPaydayDays(ClockConfig cfg, DateTime now)
    {
        int pay = Math.Clamp(cfg.payday, 1, 31);
        int dim = DateTime.DaysInMonth(now.Year, now.Month);
        var thisMonth = new DateTime(now.Year, now.Month, Math.Min(pay, dim));
        if (now.Date <= thisMonth) return (thisMonth - now.Date).Days;
        var next = now.AddMonths(1);
        int dim2 = DateTime.DaysInMonth(next.Year, next.Month);
        var nextPay = new DateTime(next.Year, next.Month, Math.Min(pay, dim2));
        return (nextPay - now.Date).Days;
    }

    public static int DaysToNextRest(ClockConfig cfg, DateTime now)
    {
        for (int i = 0; i < 7; i++)
        {
            if (!IsWorkDay(cfg, now.Date.AddDays(i))) return i;
        }
        return -1;
    }

    private static string FormatRestDays(ClockConfig cfg, DateTime now)
    {
        int d = DaysToNextRest(cfg, now);
        return d < 0 ? "-" : d.ToString();
    }

    public static bool TryLunch(ClockConfig cfg, DateTime day, out DateTime start, out DateTime end)
    {
        start = end = day;
        if (string.IsNullOrWhiteSpace(cfg.lunchStart) || string.IsNullOrWhiteSpace(cfg.lunchEnd))
            return false;
        start = ParseOnDate(day, cfg.lunchStart);
        end = ParseOnDate(day, cfg.lunchEnd);
        return end > start;
    }

    public static DateTime ParseOnDate(DateTime day, string hhmm)
    {
        if (TimeSpan.TryParse(hhmm, out var ts)) return day.Date.Add(ts);
        return day.Date;
    }

    private static DateTime WeekMonday(DateTime now)
    {
        int diff = ((int)now.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return now.Date.AddDays(-diff);
    }

    private static string FormatHms(TimeSpan ts)
    {
        if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
        int h = (int)ts.TotalHours;
        return $"{h:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private static string FormatMoney(double v) => v.ToString("N2");
}
