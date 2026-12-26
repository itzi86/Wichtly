using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;
using WichtelApp.Services;

public class UserService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public UserService(IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<List<ApplicationUser>> GetUsersAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        return await db.Users.ToListAsync();
    }

    public async Task DeleteUserAsync(string userId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        await RoundCalendar.DeleteExpiredDrawsAsync(db);

        var isMemberOfDrawnGroup = await db.GroupMembers
            .Where(membership => membership.UserId == userId)
            .AnyAsync(membership => db.DrawResults.Any(draw => draw.GroupId == membership.GroupId));

        if (isMemberOfDrawnGroup)
            throw new InvalidOperationException("Dieses Konto gehört zu einer Gruppe mit erfolgter Auslosung und kann deshalb nicht gelöscht werden.");

        var memberships = db.GroupMembers
            .Where(x => x.UserId == userId);

        db.GroupMembers.RemoveRange(memberships);

        var draws = db.DrawResults
            .Where(x => x.GiverUserId == userId || x.ReceiverUserId == userId);

        db.DrawResults.RemoveRange(draws);

        var wishes = db.Wishes
            .Where(x => x.UserId == userId);

        db.Wishes.RemoveRange(wishes);

        var user = await db.Users.FindAsync(userId);

        if (user != null)
            db.Users.Remove(user);

        await db.SaveChangesAsync();
    }
}
