using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace WichtelApp.Services;

public sealed class ChatNotifications(string connectionString, ILogger<ChatNotifications> logger) : BackgroundService
{
    public event Func<Guid, Task>? Changed;
    public event Func<int, Task>? WishesChanged;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(stoppingToken);
                var pending = Channel.CreateUnbounded<(Guid? ChatId, int? GroupId)>();
                connection.Notification += (_, e) =>
                {
                    if (e.Channel == "wichtly_chat" && Guid.TryParse(e.Payload, out var id))
                        pending.Writer.TryWrite((id, null));
                    else if (e.Channel == "wichtly_wishes" && int.TryParse(e.Payload, out var groupId))
                        pending.Writer.TryWrite((null, groupId));
                };
                await using var listen = new NpgsqlCommand("LISTEN wichtly_chat; LISTEN wichtly_wishes", connection);
                await listen.ExecuteNonQueryAsync(stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    await connection.WaitAsync(stoppingToken);
                    while (pending.Reader.TryRead(out var item))
                    {
                        if (item.ChatId is Guid id && Changed?.GetInvocationList() is { } chatHandlers)
                        {
                            foreach (Func<Guid, Task> handler in chatHandlers)
                            {
                                try { await handler(id); }
                                catch (Exception ex) { logger.LogWarning(ex, "Chat-Benachrichtigung konnte nicht zugestellt werden."); }
                            }
                        }
                        if (item.GroupId is int groupId && WishesChanged?.GetInvocationList() is { } wishHandlers)
                        {
                            foreach (Func<int, Task> handler in wishHandlers)
                            {
                                try { await handler(groupId); }
                                catch (Exception ex) { logger.LogWarning(ex, "Wunsch-Benachrichtigung konnte nicht zugestellt werden."); }
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Chat-Verbindung unterbrochen. Neuer Versuch folgt.");
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
    }
}
