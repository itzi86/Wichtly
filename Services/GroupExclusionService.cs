using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public static class GroupExclusionService
{
    public static async Task<Group> RequireManagerAsync(ApplicationDbContext db, int groupId, string userId, bool isAdmin)
    {
        var group = await db.Groups.SingleOrDefaultAsync(g => g.GroupId == groupId)
            ?? throw new InvalidOperationException("Gruppe nicht gefunden.");
        if (!isAdmin && group.CreatedByUserId != userId)
            throw new InvalidOperationException("Du darfst die Ausschlüsse dieser Gruppe nicht ändern.");
        return group;
    }

    public static async Task SetPreviousAsync(ApplicationDbContext db, int groupId, string userId, bool isAdmin, bool enabled)
    {
        var group = await RequireManagerAsync(db, groupId, userId, isAdmin);
        group.AvoidPreviousDraw = enabled;
        if (!enabled)
        {
            var history = await db.GroupExclusions.Where(e => e.GroupId == groupId && e.IsPreviousDraw).ToListAsync();
            db.GroupExclusions.RemoveRange(history);
        }
        await db.SaveChangesAsync();
    }

    public static async Task AddAsync(ApplicationDbContext db, int groupId, string userId, bool isAdmin, string first, string second)
    {
        await RequireManagerAsync(db, groupId, userId, isAdmin);
        if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second) || first == second ||
            await db.GroupMembers.CountAsync(m => m.GroupId == groupId && (m.UserId == first || m.UserId == second)) != 2)
            throw new InvalidOperationException("Bitte wähle zwei verschiedene Mitglieder dieser Gruppe.");
        var pair = DrawExclusions.Pair(first, second);
        if (await db.GroupExclusions.AnyAsync(e => e.GroupId == groupId && !e.IsPreviousDraw &&
            e.FirstUserId == pair.First && e.SecondUserId == pair.Second))
            throw new InvalidOperationException("Dieses Paar ist bereits ausgeschlossen.");
        db.GroupExclusions.Add(new GroupExclusion { GroupId = groupId, FirstUserId = pair.First, SecondUserId = pair.Second });
        await db.SaveChangesAsync();
    }

    public static async Task RemoveAsync(ApplicationDbContext db, int groupId, string userId, bool isAdmin, string first, string second)
    {
        await RequireManagerAsync(db, groupId, userId, isAdmin);
        var pair = DrawExclusions.Pair(first, second);
        var item = await db.GroupExclusions.SingleOrDefaultAsync(e => e.GroupId == groupId && !e.IsPreviousDraw &&
            e.FirstUserId == pair.First && e.SecondUserId == pair.Second);
        if (item is not null)
        {
            db.GroupExclusions.Remove(item);
            await db.SaveChangesAsync();
        }
    }
}
