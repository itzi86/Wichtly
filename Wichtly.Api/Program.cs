using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WichtelApp.Data;
using WichtelApp.Services;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("DefaultConnection");

// Lokal dieselbe Development-Konfiguration wie die Website verwenden.
if (string.IsNullOrWhiteSpace(connection) && builder.Environment.IsDevelopment())
{
    var webDevelopmentSettings = Path.GetFullPath(Path.Combine(
        builder.Environment.ContentRootPath, "..", "appsettings.Development.json"));
    if (File.Exists(webDevelopmentSettings))
    {
        var localSettings = new ConfigurationBuilder()
            .AddJsonFile(webDevelopmentSettings, optional: false)
            .Build();
        connection = localSettings.GetConnectionString("DefaultConnection");
    }
}

if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection fehlt. Bitte die Datenbankverbindung konfigurieren.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(options => options.UseNpgsql(connection));
builder.Services.AddWichtlyChat(connection);
builder.Services.AddSignalR();
builder.Services.AddHostedService<ChatHubBridge>();
builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("MobileBearer", policy => policy
        .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
        .RequireAuthenticatedUser());
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/hubs/chat") &&
        context.Request.Query.TryGetValue("access_token", out var token) &&
        !context.Request.Headers.ContainsKey("Authorization"))
        context.Request.Headers.Authorization = $"Bearer {token}";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
if (app.Environment.IsDevelopment())
{
    app.MapGet("/test", (HttpContext context) =>
    {
        context.Response.Headers.CacheControl = "no-store";
        return Results.Content(ApiTestPage.Html, "text/html; charset=utf-8");
    });
}
app.MapGroup("/auth").MapIdentityApi<ApplicationUser>();

var api = app.MapGroup("/api").RequireAuthorization("MobileBearer");
api.MapWishesAndDraws();
api.MapChats();
app.MapHub<ChatHub>("/hubs/chat");
api.MapGet("/me", async (ClaimsPrincipal principal, UserManager<ApplicationUser> users) =>
{
    var user = await users.GetUserAsync(principal);
    return user is null ? Results.Unauthorized() : Results.Ok(new
    {
        user.Id, user.Email, user.FirstName, user.LastName,
        user.Street, user.PostalCode, user.City, user.Country
    });
});
api.MapPut("/me", async (UpdateProfileRequest input, ClaimsPrincipal principal,
    UserManager<ApplicationUser> users, ApplicationDbContext db) =>
{
    var user = await users.GetUserAsync(principal);
    if (user is null) return Results.Unauthorized();
    if (input.FirstName?.Length > 100 || input.LastName?.Length > 100 ||
        input.Street?.Length > 200 || input.PostalCode?.Length > 30 ||
        input.City?.Length > 100 || input.Country?.Length > 100)
        return Results.BadRequest(new { message = "Mindestens ein Feld ist zu lang." });

    static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    user.FirstName = Clean(input.FirstName);
    user.LastName = Clean(input.LastName);
    user.FullName = Clean($"{user.FirstName} {user.LastName}");
    user.Street = Clean(input.Street);
    user.PostalCode = Clean(input.PostalCode);
    user.City = Clean(input.City);
    user.Country = Clean(input.Country);

    await using var transaction = await db.Database.BeginTransactionAsync();
    var result = await users.UpdateAsync(user);
    if (!result.Succeeded)
        return Results.BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });

    var memberships = await db.GroupMembers.Where(m => m.UserId == user.Id).ToListAsync();
    foreach (var member in memberships)
    {
        member.RealName = user.FullName;
        member.Street = user.Street;
        member.PostalCode = user.PostalCode;
        member.City = user.City;
        member.Country = user.Country;
    }
    await db.SaveChangesAsync();
    await transaction.CommitAsync();
    return Results.NoContent();
});
api.MapGet("/groups", async (ClaimsPrincipal principal, IDbContextFactory<ApplicationDbContext> factory) =>
{
    var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();
    await using var db = await factory.CreateDbContextAsync();
    var groups = await db.GroupMembers.AsNoTracking().Where(m => m.UserId == userId)
        .Select(m => new GroupSummary(m.GroupId, m.Group.Name, m.Group.EndDate,
            m.Group.Budget, m.Group.Members.Count, m.Group.CreatedByUserId == userId, m.Group.ChatEnabled))
        .ToListAsync();
    return Results.Ok(groups);
});

app.Run();

public record GroupSummary(int Id, string Name, DateOnly? EndDate, decimal? Budget, int MemberCount, bool IsLeader, bool ChatEnabled);
public record UpdateProfileRequest(string? FirstName, string? LastName, string? Street,
    string? PostalCode, string? City, string? Country);
