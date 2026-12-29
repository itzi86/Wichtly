using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public record AdminChatRow(Guid Id, string GroupName, string Giver, string Receiver,
    DateTime LastMessageUtc, int MessageCount);
public record AdminChatLine(long Id, bool FromGiver, string Body, DateTime SentAtUtc);
public record AdminChatDetail(string GroupName, string Giver, string Receiver,
    List<AdminChatLine> Messages, bool HasEarlier);

public class AdminChatService(IDbContextFactory<ApplicationDbContext> factory,
    AuthenticationStateProvider auth, ILogger<AdminChatService> logger)
{
    private async Task<string> RequireAdminAsync()
    {
        var principal = (await auth.GetAuthenticationStateAsync()).User;
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (principal.Identity?.IsAuthenticated != true || !principal.IsInRole("Admin") || id is null)
            throw new UnauthorizedAccessException();
        return id;
    }

    private static string Name(string? fullName, string? email) =>
        !string.IsNullOrWhiteSpace(fullName) ? fullName : email ?? "Unbekannt";

    public async Task<(List<AdminChatRow> Rows, int Total)> ListAsync(string? search, int page, int size)
    {
        await RequireAdminAsync();
        await using var db = await factory.CreateDbContextAsync();
        var query = db.ChatThreads.AsNoTracking().Where(t => t.Messages.Any());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.Group.Name.ToLower().Contains(term.ToLower()));
        }
        var total = await query.CountAsync();
        var raw = await query.OrderByDescending(t => t.Messages.Max(m => m.SentAtUtc))
            .Skip((Math.Max(1, page) - 1) * size).Take(size)
            .Select(t => new
            {
                t.Id, GroupName = t.Group.Name,
                GiverName = db.Users.Where(u => u.Id == t.GiverUserId).Select(u => u.FullName).FirstOrDefault(),
                GiverEmail = db.Users.Where(u => u.Id == t.GiverUserId).Select(u => u.Email).FirstOrDefault(),
                ReceiverName = db.Users.Where(u => u.Id == t.ReceiverUserId).Select(u => u.FullName).FirstOrDefault(),
                ReceiverEmail = db.Users.Where(u => u.Id == t.ReceiverUserId).Select(u => u.Email).FirstOrDefault(),
                Last = t.Messages.Max(m => m.SentAtUtc), Count = t.Messages.Count
            }).ToListAsync();
        return (raw.Select(t => new AdminChatRow(t.Id, t.GroupName, Name(t.GiverName, t.GiverEmail),
            Name(t.ReceiverName, t.ReceiverEmail), t.Last, t.Count)).ToList(), total);
    }

    public async Task<AdminChatDetail?> ReadAsync(Guid threadId, long? before = null)
    {
        var adminId = await RequireAdminAsync();
        await using var db = await factory.CreateDbContextAsync();
        var thread = await db.ChatThreads.AsNoTracking().Where(t => t.Id == threadId)
            .Select(t => new
            {
                GroupName = t.Group.Name,
                GiverName = db.Users.Where(u => u.Id == t.GiverUserId).Select(u => u.FullName).FirstOrDefault(),
                GiverEmail = db.Users.Where(u => u.Id == t.GiverUserId).Select(u => u.Email).FirstOrDefault(),
                ReceiverName = db.Users.Where(u => u.Id == t.ReceiverUserId).Select(u => u.FullName).FirstOrDefault(),
                ReceiverEmail = db.Users.Where(u => u.Id == t.ReceiverUserId).Select(u => u.Email).FirstOrDefault()
            }).SingleOrDefaultAsync();
        if (thread is null) return null;
        var messages = await db.ChatMessages.AsNoTracking()
            .Where(m => m.ThreadId == threadId && (before == null || m.Id < before))
            .OrderByDescending(m => m.Id).Take(51)
            .Select(m => new AdminChatLine(m.Id, m.FromGiver, m.Body, m.SentAtUtc)).ToListAsync();
        var earlier = messages.Count > 50;
        if (earlier) messages.RemoveAt(50);
        messages.Reverse();
        if (before is null) logger.LogInformation("Admin {AdminId} opened chat {ChatId}", adminId, threadId);
        return new AdminChatDetail(thread.GroupName, Name(thread.GiverName, thread.GiverEmail),
            Name(thread.ReceiverName, thread.ReceiverEmail), messages, earlier);
    }
}
