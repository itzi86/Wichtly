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

        await using var transaction = await db.Database.BeginTransactionAsync();
        await DrawExclusions.RememberDrawAsync(db, groupId, results);
        db.DrawResults.RemoveRange(results);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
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

        var oldResults = await db.DrawResults
            .Where(d => d.GroupId == groupId)
            .ToListAsync();

        var exclusions = await db.GroupExclusions.Where(e => e.GroupId == groupId && !e.IsPreviousDraw)
            .ToListAsync();
        if (group.AvoidPreviousDraw && oldResults.Count > 0)
            exclusions.AddRange(oldResults.Select(d => new GroupExclusion
            {
                FirstUserId = d.GiverUserId, SecondUserId = d.ReceiverUserId
            }));
        else if (group.AvoidPreviousDraw)
            exclusions.AddRange(await db.GroupExclusions.Where(e => e.GroupId == groupId && e.IsPreviousDraw).ToListAsync());

        var excludedPairs = exclusions.Select(e => DrawExclusions.Pair(e.FirstUserId, e.SecondUserId)).ToHashSet();
        var receivers = DrawExclusions.Match(members.Select(m => m.UserId).ToList(), excludedPairs);
        if (receivers is null)
            throw new InvalidOperationException("Mit diesen Ausschlüssen ist keine vollständige Auslosung möglich. Bitte ändere die Ausschlussregeln.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        await DrawExclusions.RememberDrawAsync(db, groupId, oldResults);
        db.DrawResults.RemoveRange(oldResults);

        // Create new draw
        for (int i = 0; i < members.Count; i++)
        {
            db.DrawResults.Add(new DrawResult
            {
                GroupId = groupId,
                GiverUserId = members[i].UserId,
                ReceiverUserId = receivers[i]
            });
        }

        await DrawArchiving.AddAsync(db, group, members, receivers);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
