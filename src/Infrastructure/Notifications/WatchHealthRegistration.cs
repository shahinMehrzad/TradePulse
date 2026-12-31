using Application.Notifications;
using Application.Research.Watch;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure.Notifications;

public static class WatchHealthRegistration
{
    private const string HttpClientName = "watch-health-telegram";

    /// <summary>
    /// The channels for news about the watch itself: <c>HealthAlerts:Telegram:*</c> of <paramref name="configuration"/> (the bot that tells how
    /// the system is doing), and every channel of <paramref name="alsoTo"/>. Without the bot those messages only go to <paramref name="alsoTo"/>.
    /// </summary>
    public static IServiceCollection AddWatchHealthChannels(
        this IServiceCollection services, IConfiguration configuration, params INotifier[] alsoTo)
    {
        var settings = configuration.GetSection("HealthAlerts").Get<AlertsOptions>() ?? new AlertsOptions();

        // The bot token is part of the address: the client logs nothing about its requests.
        services.AddHttpClient(HttpClientName, client =>
        {
            client.BaseAddress = new Uri("https://api.telegram.org/");
            client.Timeout = TimeSpan.FromSeconds(15);
        }).RemoveAllLoggers();

        services.AddSingleton(provider => new WatchHealthChannels(settings.Telegram.IsConfigured
            ? [new TelegramNotifier(provider.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName), Options.Create(settings)), .. alsoTo]
            : [.. alsoTo]));

        return services;
    }
}
