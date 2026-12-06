using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using RiadNova.Application.Interfaces;

namespace RiadNova.Infrastructure.Services;

public record QueuedEmail(string To, string Subject, string HtmlBody);

public class EmailQueue(Channel<QueuedEmail> channel, ILogger<EmailQueue> logger) : IEmailQueue
{
    public bool Enqueue(string to, string subject, string htmlBody)
    {
        var accepted = channel.Writer.TryWrite(new QueuedEmail(to, subject, htmlBody));
        if (!accepted)
            logger.LogWarning("Email queue rejected '{Subject}' to {Recipient}", subject, to);

        return accepted;
    }
}
