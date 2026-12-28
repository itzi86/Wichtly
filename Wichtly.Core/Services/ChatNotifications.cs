using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace WichtelApp.Services;

public sealed class ChatNotifications(string connectionString, ILogger<ChatNotifications> logger) : BackgroundService
{
    public event Func<Guid, Task>? Changed;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(stoppingToken);
                var pending = Channel.CreateUnbounded<Guid>();
                connection.Notification += (_, e) =>
                {
                    if (Guid.TryParse(e.Payload, out var id)) pending.Writer.TryWrite(id);
                };
                await using var listen = new NpgsqlCommand("LISTEN wichtly_chat", connection);
                await listen.ExecuteNonQueryAsync(stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    await connection.WaitAsync(stoppingToken);
                    while (pending.Reader.TryRead(out var id))
                    {
                        var handlers = Changed?.GetInvocationList();
                        if (handlers is null) continue;
                        foreach (Func<Guid, Task> handler in handlers)
                        {
                            try { await handler(id); }
                            catch (Exception ex) { logger.LogWarning(ex, "Chat-Benachrichtigung konnte nicht zugestellt werden."); }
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
