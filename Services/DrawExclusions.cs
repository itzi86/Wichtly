using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public static class DrawExclusions
{
    public static (string First, string Second) Pair(string first, string second) =>
        string.CompareOrdinal(first, second) < 0 ? (first, second) : (second, first);

    // Keep only unordered pairs when the group has opted in.
    public static async Task RememberDrawAsync(ApplicationDbContext db, int groupId,
        IReadOnlyCollection<DrawResult> draws, CancellationToken cancellationToken = default)
    {
        if (draws.Count == 0 || !await db.Groups.AnyAsync(g => g.GroupId == groupId && g.AvoidPreviousDraw, cancellationToken))
            return;

        var old = await db.GroupExclusions.Where(e => e.GroupId == groupId && e.IsPreviousDraw)
            .ToListAsync(cancellationToken);
        db.GroupExclusions.RemoveRange(old);
        await db.SaveChangesAsync(cancellationToken);
        foreach (var pair in draws.Select(d => Pair(d.GiverUserId, d.ReceiverUserId)).Distinct())
            db.GroupExclusions.Add(new GroupExclusion
            {
                GroupId = groupId, FirstUserId = pair.First, SecondUserId = pair.Second, IsPreviousDraw = true
            });
        await db.SaveChangesAsync(cancellationToken);
    }

    public static List<string>? Match(IReadOnlyList<string> givers, HashSet<(string, string)> excluded)
    {
        var candidates = givers.ToDictionary(giver => giver, giver => givers
            .Where(receiver => receiver != giver && !excluded.Contains(Pair(giver, receiver)))
            .OrderBy(_ => Random.Shared.Next()).ToList());
        var receiverToGiver = new Dictionary<string, string>();

        bool Assign(string giver, HashSet<string> visited)
        {
            foreach (var receiver in candidates[giver])
            {
                if (!visited.Add(receiver))
                    continue;
                if (!receiverToGiver.TryGetValue(receiver, out var previous) || Assign(previous, visited))
                {
                    receiverToGiver[receiver] = giver;
                    return true;
                }
            }
            return false;
        }

        foreach (var giver in givers.OrderBy(_ => Random.Shared.Next()))
            if (!Assign(giver, new HashSet<string>()))
                return null;

        var assignments = receiverToGiver.ToDictionary(pair => pair.Value, pair => pair.Key);
        return givers.Select(giver => assignments[giver]).ToList();
    }
}
