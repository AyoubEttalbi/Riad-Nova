using System.Net.Http.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using RiadNova.Application.Interfaces;
using RiadNova.Infrastructure.Options;

namespace RiadNova.Infrastructure.Services;

public class EmailService(IOptions<EmailSettings> options, ILogger<EmailService> logger) : IEmailService
{
    private static readonly HttpClient BrevoClient = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly EmailSettings _settings = options.Value;

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
        => string.IsNullOrWhiteSpace(_settings.BrevoApiKey)
            ? SendWithSmtpAsync(to, subject, htmlBody, ct)
            : SendWithBrevoAsync(to, subject, htmlBody, ct);

    private async Task SendWithBrevoAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _settings.BrevoApiUrl)
        {
            Content = JsonContent.Create(new
            {
                sender = new { name = _settings.SenderName, email = _settings.SenderEmail },
                to = new[] { new { email = to } },
                subject,
                htmlContent = htmlBody
            })
        };
        request.Headers.Add("api-key", _settings.BrevoApiKey);
        request.Headers.Add("accept", "application/json");

        using var response = await BrevoClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Brevo rejected the email ({(int)response.StatusCode}): {detail}");
        }

        logger.LogInformation("Email '{Subject}' sent to {Recipient} through Brevo", subject, to);
    }

    private async Task SendWithSmtpAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new SmtpClient();
        var socketOptions = _settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None;

        await client.ConnectAsync(_settings.Host, _settings.Port, socketOptions, ct);

        if (!string.IsNullOrWhiteSpace(_settings.UserName))
            await client.AuthenticateAsync(_settings.UserName, _settings.Password ?? string.Empty, ct);

        await client.SendAsync(FormatOptions.Default, new SmtpSendRequest(message), ct);
        await client.DisconnectAsync(quit: true, ct);

        logger.LogInformation("Email '{Subject}' sent to {Recipient} through SMTP {Host}:{Port}", subject, to, _settings.Host, _settings.Port);
    }
}
