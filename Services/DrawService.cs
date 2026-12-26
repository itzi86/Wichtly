using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;
using WichtelApp.Services;

public class DrawService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public DrawService(IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    // =========================================
    // GET ALL DRAWS
    // =========================================

    public async Task<List<DrawResult>> GetDrawsAsync()
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        await RoundCalendar.DeleteExpiredDrawsAsync(db);

        return await db.DrawResults
            .Include(d => d.Group)
            .Include(d => d.GiverUser)
            .Include(d => d.ReceiverUser)
            .ToListAsync();
    }

    // =========================================
    // RESET DRAW FOR A GROUP
    // =========================================

    public async Task ResetDrawAsync(int groupId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        var results = await db.DrawResults
            .Where(x => x.GroupId == groupId)
            .ToListAsync();

        db.DrawResults.RemoveRange(results);

        await db.SaveChangesAsync();
    }

    // =========================================
    // DRAW LOTS FOR GROUP
    // Nobody can draw themselves
    // =========================================

    public async Task DrawGroupAsync(int groupId)
    {
        using var db = await _dbFactory.CreateDbContextAsync();

        var group = await db.Groups.FirstOrDefaultAsync(item => item.GroupId == groupId);
        if (group is null)
            throw new InvalidOperationException("Die Gruppe wurde nicht gefunden.");
        if (!group.EndDate.HasValue)
            throw new InvalidOperationException("Bitte lege vor der Auslosung ein Datum für die Wichtelrunde fest.");
        if (group.EndDate.Value < RoundCalendar.Today)
            throw new InvalidOperationException("Die Wichtelrunde ist beendet. Bitte lege zuerst ein neues Datum fest.");

        var members = await db.GroupMembers
            .Where(m => m.GroupId == groupId)
            .ToListAsync();

        if (members.Count < 2)
            throw new InvalidOperationException("Mindestens zwei Mitglieder sind für die Auslosung erforderlich.");

        var rnd = new Random();
        List<GroupMember> shuffled;

        // Shuffle until no one draws themselves
        do
        {
            shuffled = members
                .OrderBy(x => rnd.Next())
                .ToList();

        } while (members
            .Zip(shuffled)
            .Any(x => x.First.UserId == x.Second.UserId));

        // Remove old draw
        var oldResults = await db.DrawResults
            .Where(d => d.GroupId == groupId)
            .ToListAsync();

        db.DrawResults.RemoveRange(oldResults);

        // Create new draw
        for (int i = 0; i < members.Count; i++)
        {
            db.DrawResults.Add(new DrawResult
            {
                GroupId = groupId,
                GiverUserId = members[i].UserId,
                ReceiverUserId = shuffled[i].UserId
            });
        }

        await db.SaveChangesAsync();
    }
}
