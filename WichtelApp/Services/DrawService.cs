using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

public class DrawService
{
    private readonly ApplicationDbContext _db;

    public DrawService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<DrawResult>> GetDrawsAsync()
    {
        return await _db.DrawResults
            .Include(d => d.Group)
            .Include(d => d.GiverUser)
            .Include(d => d.ReceiverUser)
            .ToListAsync();
    }

    public async Task ResetDrawAsync(int groupId)
    {
        var results = await _db.DrawResults
            .Where(x => x.GroupId == groupId)
            .ToListAsync();

        _db.DrawResults.RemoveRange(results);

        await _db.SaveChangesAsync();
    }
}