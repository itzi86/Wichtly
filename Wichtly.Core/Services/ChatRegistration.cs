using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace WichtelApp.Services;

public static class ChatRegistration
{
    public static IServiceCollection AddWichtlyChat(this IServiceCollection services, string connectionString)
    {
        services.AddScoped<ChatService>();
        services.AddScoped<WishNotificationService>();
        services.AddSingleton(sp => new ChatNotifications(connectionString,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ChatNotifications>>()));
        services.AddHostedService(sp => sp.GetRequiredService<ChatNotifications>());
        return services;
    }
}
