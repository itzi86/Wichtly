using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public record NewWishNotice(int GroupId, string GroupName, int Count);

public class WishNotificationService(IDbContextFactory<ApplicationDbContext> factory)
{
    public async Task<List<NewWishNotice>> ListAsync(string userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var today = RoundCalendar.Today;
        return await db.DrawResults
            .Where(d => d.GiverUserId == userId && d.Group.EndDate != null && d.Group.EndDate >= today &&
                db.GroupMembers.Any(m => m.GroupId == d.GroupId && m.UserId == userId) &&
                db.Wishes.Any(w => w.GroupId == d.GroupId && w.UserId == d.ReceiverUserId &&
                    w.WishId > d.LastViewedWishId))
            .Select(d => new NewWishNotice(d.GroupId, d.Group.Name,
                db.Wishes.Count(w => w.GroupId == d.GroupId && w.UserId == d.ReceiverUserId &&
                    w.WishId > d.LastViewedWishId)))
            .ToListAsync();
    }

    public async Task MarkViewedAsync(int drawId, string giverId, int lastWishId)
    {
        if (lastWishId <= 0) return;
        await using var db = await factory.CreateDbContextAsync();
        await db.DrawResults.Where(d => d.Id == drawId && d.GiverUserId == giverId &&
                d.LastViewedWishId < lastWishId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(d => d.LastViewedWishId, lastWishId));
    }

    public static Task NotifyChangedAsync(ApplicationDbContext db, int groupId) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_notify('wichtly_wishes', {groupId.ToString()})");
}
