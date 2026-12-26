using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public static class RoundCalendar
{
    private static readonly TimeZoneInfo TimeZone = FindTimeZone();

    public static DateOnly Today => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZone));

    public static TimeSpan UntilNextDay()
    {
        var utcNow = DateTime.UtcNow;
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, TimeZone);
        var nextMidnight = DateTime.SpecifyKind(localNow.Date.AddDays(1), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(nextMidnight, TimeZone) - utcNow + TimeSpan.FromSeconds(2);
    }

    public static Task<int> DeleteExpiredDrawsAsync(
        ApplicationDbContext db, int? groupId = null, CancellationToken cancellationToken = default)
    {
        var today = Today;
        var draws = db.DrawResults.Where(draw =>
            draw.Group.EndDate.HasValue && draw.Group.EndDate.Value < today);
        if (groupId.HasValue)
            draws = draws.Where(draw => draw.GroupId == groupId.Value);

        return draws.ExecuteDeleteAsync(cancellationToken);
    }

    private static TimeZoneInfo FindTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Vienna", out var zone) ||
            TimeZoneInfo.TryFindSystemTimeZoneById("W. Europe Standard Time", out zone))
            return zone;

        throw new TimeZoneNotFoundException("Die Zeitzone für die Wichtelrunden wurde nicht gefunden.");
    }
}
