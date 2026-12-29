using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;
using WichtelApp.Services;

internal static class WishAndDrawEndpoints
{
    public static void MapWishesAndDraws(this RouteGroupBuilder api)
    {
        api.MapGet("/groups/{groupId:int}/wishes", GetWishes);
        api.MapPost("/groups/{groupId:int}/wishes", AddWish);
        api.MapDelete("/groups/{groupId:int}/wishes/{wishId:int}", DeleteWish);
        api.MapGet("/draws", GetDraws);
        api.MapGet("/draws/{groupId:int}", GetDraw);
    }

    private static string? UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    private static Task<bool> IsMember(ApplicationDbContext db, int groupId, string userId, CancellationToken ct) =>
        db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    private static async Task<IResult> GetWishes(int groupId, ClaimsPrincipal user,
        IDbContextFactory<ApplicationDbContext> factory, CancellationToken ct)
    {
        var id = UserId(user);
        if (id is null) return Results.Unauthorized();
        await using var db = await factory.CreateDbContextAsync(ct);
        if (!await IsMember(db, groupId, id, ct)) return Results.NotFound();
        var wishes = await db.Wishes.AsNoTracking().Where(w => w.GroupId == groupId && w.UserId == id)
            .OrderBy(w => w.WishId)
            .Select(w => new WishDto(w.WishId, w.Title, w.Link, w.Price)).ToListAsync(ct);
        return Results.Ok(wishes);
    }

    private static async Task<IResult> AddWish(int groupId, WishInput input, ClaimsPrincipal user,
        IDbContextFactory<ApplicationDbContext> factory, CancellationToken ct)
    {
        var id = UserId(user);
        if (id is null) return Results.Unauthorized();
        await using var db = await factory.CreateDbContextAsync(ct);
        if (!await IsMember(db, groupId, id, ct)) return Results.NotFound();
        var title = input.Title?.Trim();
        var link = string.IsNullOrWhiteSpace(input.Link) ? null : input.Link.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200 ||
            (input.Price.HasValue && input.Price.Value < 0) ||
            (link is not null && (link.Length > 2048 || !Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))))
            return Results.BadRequest(new { error = "Titel, Preis oder Link ist ungültig." });
        var wish = new Wish { UserId = id, GroupId = groupId, Title = title, Link = link, Price = input.Price };
        db.Wishes.Add(wish);
        await db.SaveChangesAsync(ct);
        await WishNotificationService.NotifyChangedAsync(db, groupId);
        return Results.Created($"/api/groups/{groupId}/wishes/{wish.WishId}",
            new WishDto(wish.WishId, wish.Title, wish.Link, wish.Price));
    }

    private static async Task<IResult> DeleteWish(int groupId, int wishId, ClaimsPrincipal user,
        IDbContextFactory<ApplicationDbContext> factory, CancellationToken ct)
    {
        var id = UserId(user);
        if (id is null) return Results.Unauthorized();
        await using var db = await factory.CreateDbContextAsync(ct);
        if (!await IsMember(db, groupId, id, ct)) return Results.NotFound();
        var wish = await db.Wishes.FirstOrDefaultAsync(w =>
            w.WishId == wishId && w.GroupId == groupId && w.UserId == id, ct);
        if (wish is null) return Results.NotFound();
        db.Wishes.Remove(wish);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> GetDraws(ClaimsPrincipal user,
        IDbContextFactory<ApplicationDbContext> factory, CancellationToken ct)
    {
        var id = UserId(user);
        if (id is null) return Results.Unauthorized();
        await using var db = await factory.CreateDbContextAsync(ct);
        var today = RoundCalendar.Today;
        var draws = await db.DrawResults.AsNoTracking().Where(d => d.GiverUserId == id &&
                (!d.Group.EndDate.HasValue || d.Group.EndDate.Value >= today) &&
                db.GroupMembers.Any(m => m.GroupId == d.GroupId && m.UserId == id))
            .OrderBy(d => d.Group.Name)
            .Select(d => new DrawSummary(d.GroupId, d.Group.Name)).ToListAsync(ct);
        return Results.Ok(draws);
    }

    private static async Task<IResult> GetDraw(int groupId, ClaimsPrincipal user,
        IDbContextFactory<ApplicationDbContext> factory, CancellationToken ct)
    {
        var id = UserId(user);
        if (id is null) return Results.Unauthorized();
        await using var db = await factory.CreateDbContextAsync(ct);
        if (!await IsMember(db, groupId, id, ct)) return Results.NotFound();
        var today = RoundCalendar.Today;
        var draw = await db.DrawResults.AsNoTracking().Include(d => d.Group).Include(d => d.ReceiverUser)
            .FirstOrDefaultAsync(d => d.GroupId == groupId && d.GiverUserId == id &&
                (!d.Group.EndDate.HasValue || d.Group.EndDate.Value >= today), ct);
        if (draw is null) return Results.NotFound();
        var member = await db.GroupMembers.AsNoTracking().FirstOrDefaultAsync(m =>
            m.GroupId == groupId && m.UserId == draw.ReceiverUserId, ct);
        var name = !string.IsNullOrWhiteSpace(member?.RealName) ? member.RealName :
            string.Join(" ", new[] { draw.ReceiverUser.FirstName, draw.ReceiverUser.LastName }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
        if (string.IsNullOrWhiteSpace(name)) name = draw.ReceiverUser.Email ?? "Unbekannt";
        var wishes = await db.Wishes.AsNoTracking()
            .Where(w => w.GroupId == groupId && w.UserId == draw.ReceiverUserId)
            .OrderBy(w => w.WishId).Select(w => new WishDto(w.WishId, w.Title, w.Link, w.Price)).ToListAsync(ct);
        var lastWishId = wishes.Count == 0 ? 0 : wishes[^1].Id;
        if (lastWishId > draw.LastViewedWishId)
            await db.DrawResults.Where(d => d.Id == draw.Id && d.GiverUserId == id && d.LastViewedWishId < lastWishId)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.LastViewedWishId, lastWishId), ct);
        return Results.Ok(new DrawDetail(groupId, draw.Group.Name, name,
            member?.Street, member?.PostalCode, member?.City, member?.Country, wishes, draw.Group.ChatEnabled));
    }
}

internal record WishInput(string? Title, string? Link, decimal? Price);
internal record WishDto(int Id, string Title, string? Link, decimal? Price);
internal record DrawSummary(int GroupId, string GroupName);
internal record DrawDetail(int GroupId, string GroupName, string ReceiverName,
    string? Street, string? PostalCode, string? City, string? Country, List<WishDto> Wishes, bool ChatEnabled);
