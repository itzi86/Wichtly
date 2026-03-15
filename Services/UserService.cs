using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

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