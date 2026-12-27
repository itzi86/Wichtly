using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public static class DrawArchiving
{
    public static async Task AddAsync(ApplicationDbContext db, Group group, IReadOnlyList<GroupMember> members,
        IReadOnlyList<string> receivers, CancellationToken cancellationToken = default)
    {
        var ids = members.Select(m => m.UserId).ToArray();
        var users = await db.Users.Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.UserName }).ToDictionaryAsync(u => u.Id, cancellationToken);
        string Name(string id)
        {
            var member = members.FirstOrDefault(m => m.UserId == id);
            if (!string.IsNullOrWhiteSpace(member?.RealName)) return member.RealName;
            if (!users.TryGetValue(id, out var user)) return "Unbekannt";
            var fullName = string.Join(" ", new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return string.IsNullOrWhiteSpace(fullName) ? user.UserName ?? "Unbekannt" : fullName;
        }

        var archive = new DrawArchive { GroupId = group.GroupId, GroupName = group.Name,
            RoundDate = group.EndDate, CapturedAtUtc = DateTime.UtcNow };
        for (var i = 0; i < members.Count; i++)
            archive.Entries.Add(new DrawArchiveEntry { GiverUserId = members[i].UserId,
                ReceiverUserId = receivers[i], GiverName = Name(members[i].UserId), ReceiverName = Name(receivers[i]) });
        db.DrawArchives.Add(archive);
    }
}
