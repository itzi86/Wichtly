using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

public class GroupService
{
    private readonly ApplicationDbContext _db;

    public GroupService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Group>> GetGroupsAsync()
    {
        return await _db.Groups
            .Include(g => g.Members)
            .ThenInclude(m => m.User)
            .OrderBy(g => g.Name)
            .ToListAsync();
    }

    public async Task<Group?> GetGroupAsync(int id)
    {
        return await _db.Groups
            .Include(g => g.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.GroupId == id);
    }

    public async Task DeleteGroupAsync(int groupId)
    {
        var members = _db.GroupMembers
            .Where(x => x.GroupId == groupId);

        _db.GroupMembers.RemoveRange(members);

        var draws = _db.DrawResults
            .Where(x => x.GroupId == groupId);

        _db.DrawResults.RemoveRange(draws);

        var group = await _db.Groups.FindAsync(groupId);

        if (group != null)
            _db.Groups.Remove(group);

        await _db.SaveChangesAsync();
    }
}