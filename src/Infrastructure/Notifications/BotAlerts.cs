using Application.Bots;
using Application.Dtos.Bots;
using Application.Interfaces;
using Application.Notifications;
using Application.Queries.Bots;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Notifications;

/// <summary>Where the news about trading bots goes (<c>BotAlerts:Telegram:*</c>). Without it set, nothing is watched.</summary>
public sealed class BotAlertsOptions
{
    public const string SectionName = "BotAlerts";

    public string InstanceName { get; set; } = "";
    public TelegramOptions Telegram { get; set; } = new();
}

/// <summary>
/// Asks <see cref="BotWatch"/> every half minute and sends what it says. It runs in the API, not beside the bots, so that it can tell when
/// their machine or their program is gone. A message that cannot be sent is tried again on the next round.
/// </summary>
public sealed class BotAlertDispatcher(
    IServiceScopeFactory scopes, IHttpClientFactory httpClients, IOptions<BotAlertsOptions> options, TimeProvider time,
    ILogger<BotAlertDispatcher> logger) : BackgroundService
{
    public const string HttpClientName = "bot-alerts-telegram";

    private static readonly TimeSpan Every = TimeSpan.FromSeconds(30);
    private const int MaxWaiting = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Telegram.IsConfigured)
        {
            logger.LogInformation("No Telegram bot is set for the trading bots (BotAlerts:Telegram): their failures are only shown in the panel.");
            return;
        }

        var label = string.IsNullOrWhiteSpace(settings.InstanceName) ? "tradepulse" : settings.InstanceName.Trim();
        var telegram = new TelegramNotifier(httpClients.CreateClient(HttpClientName),
            Options.Create(new AlertsOptions { InstanceName = $"{label} bots", Telegram = settings.Telegram }));
        var watch = new BotWatch(time);
        var waiting = new Queue<Alert>();

        using var timer = new PeriodicTimer(Every);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var bots = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                    .SendAsync<GetBotsQuery, IReadOnlyList<BotOverview>>(new GetBotsQuery(Guid.Empty), stoppingToken);
                foreach (var alert in watch.Look(bots))
                    waiting.Enqueue(alert);
                while (waiting.Count > MaxWaiting)
                    waiting.Dequeue();

                while (waiting.TryPeek(out var next))
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    timeout.CancelAfter(TimeSpan.FromSeconds(20));
                    await telegram.SendAsync(next, timeout.Token);
                    waiting.Dequeue();
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // The exception can carry the address of the request, which holds the bot token: only what the notifier chose to say.
                logger.LogWarning("The trading bots could not be watched or a message not sent: {Reason}",
                    ex is NotificationException ? ex.Message : ex.GetType().Name);
            }
        }
    }
}
