using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WichtelApp.Services;

[Authorize(Policy = "MobileBearer")]
public sealed class ChatHub : Hub { }

public sealed class ChatHubBridge(ChatNotifications notifications, IServiceScopeFactory scopes,
    IHubContext<ChatHub> hub, ILogger<ChatHubBridge> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        notifications.Changed += NotifyAsync;
        return Task.CompletedTask;
    }

    private async Task NotifyAsync(Guid id)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var users = await scope.ServiceProvider.GetRequiredService<ChatService>().ParticipantsAsync(id);
            if (users.Length > 0) await hub.Clients.Users(users).SendAsync("ChatChanged", id);
        }
        catch (Exception ex) { logger.LogWarning(ex, "Chat-Benachrichtigung fehlgeschlagen."); }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        notifications.Changed -= NotifyAsync;
        return Task.CompletedTask;
    }
}

public record SendChatRequest(string? Body);

public static class ChatEndpoints
{
    public static void MapChats(this RouteGroupBuilder api)
    {
        api.MapGet("/chats", async (ClaimsPrincipal user, ChatService chats) =>
            user.FindFirstValue(ClaimTypes.NameIdentifier) is string id
                ? Results.Ok(await chats.ListAsync(id)) : Results.Unauthorized());
        api.MapGet("/chats/{threadId:guid}", async (Guid threadId, long? before, ClaimsPrincipal user, ChatService chats) =>
        {
            if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not string id) return Results.Unauthorized();
            var page = await chats.ReadAsync(id, threadId, before);
            return page is null ? Results.NotFound() : Results.Ok(page);
        });
        api.MapPost("/chats/{threadId:guid}/messages", async (Guid threadId, SendChatRequest input,
            ClaimsPrincipal user, ChatService chats) =>
        {
            if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not string id) return Results.Unauthorized();
            return await chats.SendAsync(id, threadId, input.Body) ? Results.NoContent() : Results.BadRequest();
        });
        api.MapPost("/chats/{threadId:guid}/read", async (Guid threadId, ClaimsPrincipal user, ChatService chats) =>
        {
            if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not string id) return Results.Unauthorized();
            if (await chats.ReadAsync(id, threadId) is null) return Results.NotFound();
            await chats.MarkReadAsync(id, threadId);
            return Results.NoContent();
        });
    }
}
