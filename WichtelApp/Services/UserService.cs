using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

public class UserService
{
    private readonly ApplicationDbContext _db;

    public UserService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ApplicationUser>> GetUsersAsync()
    {
        return await _db.Users.ToListAsync();
    }

    public async Task DeleteUserAsync(string userId)
    {
        var memberships = _db.GroupMembers
            .Where(x => x.UserId == userId);

        _db.GroupMembers.RemoveRange(memberships);

        var draws = _db.DrawResults
            .Where(x => x.GiverUserId == userId || x.ReceiverUserId == userId);

        _db.DrawResults.RemoveRange(draws);

        var wishes = _db.Wishes
            .Where(x => x.UserId == userId);

        _db.Wishes.RemoveRange(wishes);

        var user = await _db.Users.FindAsync(userId);

        if (user != null)
            _db.Users.Remove(user);

        await _db.SaveChangesAsync();
    }
}