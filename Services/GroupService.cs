using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

public class GroupService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public GroupService(IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<List<Group>> GetGroupsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        return await db.Groups
            .Include(g => g.CreatedByUser)
            .Include(g => g.Members)
                .ThenInclude(m => m.User)
            .OrderBy(g => g.Name)
            .ToListAsync();
    }

    public async Task<Group?> GetGroupAsync(int id)
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        return await db.Groups
            .Include(g => g.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.GroupId == id);
    }

    public async Task DeleteGroupAsync(int groupId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        var members = db.GroupMembers
            .Where(x => x.GroupId == groupId);

        db.GroupMembers.RemoveRange(members);

        var draws = db.DrawResults
            .Where(x => x.GroupId == groupId);

        db.DrawResults.RemoveRange(draws);

        var group = await db.Groups.FindAsync(groupId);

        if (group != null)
            db.Groups.Remove(group);

        await db.SaveChangesAsync();
    }
}