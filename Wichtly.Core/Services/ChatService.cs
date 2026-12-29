using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;

namespace WichtelApp.Services;

public record ChatSummary(Guid Id, int GroupId, string GroupName, DateOnly? RoundDate,
    bool IsGiver, bool CanSend, bool HasUnread);
public record ChatLine(long Id, string Body, DateTime SentAtUtc, bool IsMine);
public record ChatPage(ChatSummary Thread, List<ChatLine> Messages, bool HasEarlier);

public class ChatService(IDbContextFactory<ApplicationDbContext> factory)
{
    private static IQueryable<ChatThread> Visible(ApplicationDbContext db, string userId) =>
        db.ChatThreads.Where(t => t.Group.ChatEnabled && (t.GiverUserId == userId || t.ReceiverUserId == userId) &&
            db.GroupMembers.Any(m => m.GroupId == t.GroupId && m.UserId == userId));

    private static IQueryable<ChatSummary> Summaries(ApplicationDbContext db, string userId,
        IQueryable<ChatThread> threads)
    {
        var today = RoundCalendar.Today;
        return threads.Select(t => new ChatSummary(t.Id, t.GroupId, t.Group.Name, t.RoundDate,
            t.GiverUserId == userId,
            t.Group.EndDate != null && t.Group.EndDate >= today &&
            db.DrawResults.Any(d => d.Id == t.DrawResultId && d.GroupId == t.GroupId &&
                d.GiverUserId == t.GiverUserId && d.ReceiverUserId == t.ReceiverUserId),
            t.Messages.Any(m => m.FromGiver != (t.GiverUserId == userId) &&
                m.Id > (t.GiverUserId == userId ? t.GiverReadId : t.ReceiverReadId))));
    }

    public async Task<List<ChatSummary>> ListAsync(string userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var threads = Visible(db, userId).OrderByDescending(t => t.RoundDate);
        return await Summaries(db, userId, threads).ToListAsync();
    }

    public async Task<ChatPage?> ReadAsync(string userId, Guid id, long? before = null)
    {
        await using var db = await factory.CreateDbContextAsync();
        var thread = await Summaries(db, userId, Visible(db, userId).Where(t => t.Id == id)).SingleOrDefaultAsync();
        if (thread is null) return null;
        var messages = await db.ChatMessages.Where(m => m.ThreadId == id && (before == null || m.Id < before))
            .OrderByDescending(m => m.Id).Take(51)
            .Select(m => new ChatLine(m.Id, m.Body, m.SentAtUtc, m.FromGiver == thread.IsGiver))
            .ToListAsync();
        var earlier = messages.Count > 50;
        if (earlier) messages.RemoveAt(50);
        messages.Reverse();
        return new ChatPage(thread, messages, earlier);
    }

    public async Task<bool> SendAsync(string userId, Guid id, string? body)
    {
        body = body?.Trim();
        if (string.IsNullOrEmpty(body) || body.Length > 2000) return false;
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        var thread = await Summaries(db, userId, Visible(db, userId).Where(t => t.Id == id)).SingleOrDefaultAsync();
        if (thread is null || !thread.CanSend) return false;
        db.ChatMessages.Add(new ChatMessage { ThreadId = id, Body = body, FromGiver = thread.IsGiver,
            SentAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_notify('wichtly_chat', {id.ToString()})");
        await tx.CommitAsync();
        return true;
    }

    public async Task MarkReadAsync(string userId, Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var thread = await Visible(db, userId).SingleOrDefaultAsync(t => t.Id == id);
        if (thread is null) return;
        var last = await db.ChatMessages.Where(m => m.ThreadId == id).MaxAsync(m => (long?)m.Id) ?? 0;
        if (thread.GiverUserId == userId) thread.GiverReadId = Math.Max(thread.GiverReadId, last);
        else thread.ReceiverReadId = Math.Max(thread.ReceiverReadId, last);
        await db.SaveChangesAsync();
    }

    public async Task<string[]> ParticipantsAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var thread = await db.ChatThreads.Where(t => t.Id == id && t.Group.ChatEnabled)
            .Select(t => new { t.GiverUserId, t.ReceiverUserId, t.GroupId }).SingleOrDefaultAsync();
        if (thread is null) return [];
        return await db.GroupMembers.Where(m => m.GroupId == thread.GroupId &&
            (m.UserId == thread.GiverUserId || m.UserId == thread.ReceiverUserId))
            .Select(m => m.UserId).Distinct().ToArrayAsync();
    }
}
