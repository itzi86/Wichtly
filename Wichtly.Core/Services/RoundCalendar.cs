using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public static class RoundCalendar
{
    private static readonly TimeZoneInfo TimeZone = FindTimeZone();

    public static DateOnly Today => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZone));

    public static DateOnly NextChristmas
    {
        get
        {
            var today = Today;
            var christmas = new DateOnly(today.Year, 12, 24);
            return christmas < today ? christmas.AddYears(1) : christmas;
        }
    }

    public static TimeSpan UntilNextDay()
    {
        var utcNow = DateTime.UtcNow;
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, TimeZone);
        var nextMidnight = DateTime.SpecifyKind(localNow.Date.AddDays(1), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(nextMidnight, TimeZone) - utcNow + TimeSpan.FromSeconds(2);
    }

    public static async Task<int> DeleteExpiredDrawsAsync(
        ApplicationDbContext db, int? groupId = null, CancellationToken cancellationToken = default)
    {
        var today = Today;
        var draws = db.DrawResults.Where(draw =>
            draw.Group.EndDate.HasValue && draw.Group.EndDate.Value < today);
        if (groupId.HasValue)
            draws = draws.Where(draw => draw.GroupId == groupId.Value);

        var groupIds = await draws.Select(d => d.GroupId).Distinct().ToListAsync(cancellationToken);
        var removed = 0;
        foreach (var id in groupIds)
        {
            await using var transaction = db.Database.CurrentTransaction is null
                ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
            var results = await db.DrawResults.Where(d => d.GroupId == id &&
                d.Group.EndDate.HasValue && d.Group.EndDate.Value < today).ToListAsync(cancellationToken);
            if (results.Count > 0)
            {
                await DrawExclusions.RememberDrawAsync(db, id, results, cancellationToken);
                db.DrawResults.RemoveRange(results);
                await db.SaveChangesAsync(cancellationToken);
                removed += results.Count;
            }
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
        }
        return removed;
    }

    private static TimeZoneInfo FindTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Vienna", out var zone) ||
            TimeZoneInfo.TryFindSystemTimeZoneById("W. Europe Standard Time", out zone))
            return zone;

        throw new TimeZoneNotFoundException("Die Zeitzone für die Wichtelrunden wurde nicht gefunden.");
    }
}
