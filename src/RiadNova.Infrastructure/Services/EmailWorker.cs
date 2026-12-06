using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RiadNova.Application.Interfaces;

namespace RiadNova.Infrastructure.Services;

public class EmailWorker(
    Channel<QueuedEmail> channel,
    IServiceScopeFactory scopeFactory,
    ILogger<EmailWorker> logger) : BackgroundService
{
    private readonly CancellationTokenSource _workerCancellation = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, _workerCancellation.Token);

        await foreach (var message in channel.Reader.ReadAllAsync(linked.Token))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                await SendWithRetryAsync(emailService, message);
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not process queued email '{Subject}'", message.Subject);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        using var grace = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        grace.CancelAfter(TimeSpan.FromSeconds(10));

        try
        {
            while (channel.Reader.Count > 0 && !grace.IsCancellationRequested)
                await Task.Delay(50, grace.Token);
        }
        catch (OperationCanceledException)
        {
        }

        var dropped = channel.Reader.Count;
        if (dropped > 0)
            logger.LogWarning("{Count} queued email(s) were not delivered before shutdown", dropped);

        channel.Writer.TryComplete();
        _workerCancellation.Cancel();
        await base.StopAsync(cancellationToken);
    }

    private async Task SendWithRetryAsync(IEmailService emailService, QueuedEmail message)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var delivered = false;
            try
            {
                using var sendCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                await emailService.SendAsync(message.To, message.Subject, message.HtmlBody, sendCancellation.Token);
                delivered = true;
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("SMTP attempt {Attempt}/3 timed out for '{Subject}'", attempt, message.Subject);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "SMTP attempt {Attempt}/3 failed for '{Subject}'", attempt, message.Subject);
            }

            if (delivered)
                return;

            if (attempt < 3)
                await Task.Delay(TimeSpan.FromMilliseconds(500 * attempt), CancellationToken.None);
            else
                logger.LogError("SMTP delivery failed permanently for '{Subject}'", message.Subject);
        }
    }
}
