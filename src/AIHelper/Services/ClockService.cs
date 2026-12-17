namespace AIHelper.Services;

/// <summary>
/// 工作钟计算逻辑（距下班 / 距周五 / 距发薪日 / 今日已赚）。
/// </summary>
public static class ClockService
{
    /// <summary>解析 "HH:mm" 为当天的时间点。</summary>
    public static DateTime ParseTodayTime(string hhmm)
    {
        if (TimeSpan.TryParse(hhmm, out var ts))
            return DateTime.Today.Add(ts);
        return DateTime.Today;
    }

    /// <summary>判断今天是否是工作日。</summary>
    public static bool IsWorkDay(ClockConfig cfg)
    {
        var dayName = DateTime.Now.DayOfWeek switch
        {
            DayOfWeek.Monday => "周一",
            DayOfWeek.Tuesday => "周二",
            DayOfWeek.Wednesday => "周三",
            DayOfWeek.Thursday => "周四",
            DayOfWeek.Friday => "周五",
            DayOfWeek.Saturday => "周六",
            _ => "周日"
        };
        return cfg.workDays.Contains(dayName);
    }

    /// <summary>距下班倒计时文本。</summary>
    public static string GetOffWorkText(ClockConfig cfg)
    {
        var now = DateTime.Now;
        var end = ParseTodayTime(cfg.workEnd);
        if (!IsWorkDay(cfg)) return "今天休息";
        if (now >= end) return "已下班";
        var diff = end - now;
        return $"距下班 {diff.Hours}时{diff.Minutes}分{diff.Seconds}秒";
    }

    /// <summary>距周五 18:00 倒计时文本。</summary>
    public static string GetFridayText()
    {
        var now = DateTime.Now;
        var daysUntilFriday = ((int)DayOfWeek.Friday - (int)now.DayOfWeek + 7) % 7;
        if (daysUntilFriday == 0 && now.Hour >= 18) daysUntilFriday = 7;
        var friday = DateTime.Today.AddDays(daysUntilFriday).AddHours(18);
        var diff = friday - now;
        return $"距周五 {diff.Days}天{diff.Hours}时{diff.Minutes}分";
    }

    /// <summary>距发薪日倒计时文本。</summary>
    public static string GetPaydayText(ClockConfig cfg)
    {
        var now = DateTime.Now;
        var day = Math.Clamp(cfg.payday, 1, 28);
        var paydayThisMonth = new DateTime(now.Year, now.Month, day, 0, 0, 0);
        var target = now < paydayThisMonth ? paydayThisMonth : paydayThisMonth.AddMonths(1);
        var diff = target - now;
        return $"距发薪日 {diff.Days}天{diff.Hours}时{diff.Minutes}分";
    }

    /// <summary>今日已赚（按当天上班时长比例 × dailyIncome）。</summary>
    public static string GetEarned(ClockConfig cfg)
    {
        var now = DateTime.Now;
        if (!IsWorkDay(cfg)) return "今日 ¥0.00";
        var start = ParseTodayTime(cfg.workStart);
        var end = ParseTodayTime(cfg.workEnd);
        var totalSpan = (end - start).TotalMinutes;
        if (totalSpan <= 0) return "今日 ¥0.00";
        if (now < start) return "今日 ¥0.00";
        if (now > end) return $"今日 ¥{cfg.dailyIncome:F2}";
        var worked = (now - start).TotalMinutes;
        var earned = cfg.dailyIncome * worked / totalSpan;
        return $"今日 ¥{earned:F2}";
    }
}
