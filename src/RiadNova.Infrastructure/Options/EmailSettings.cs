namespace RiadNova.Infrastructure.Options;

public class EmailSettings
{
    public const string SectionName = "Email";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool UseSsl { get; set; }
    public string SenderName { get; set; } = "Riad Nova";
    public string SenderEmail { get; set; } = "no-reply@riadnova.ma";
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? BrevoApiKey { get; set; }
    public string BrevoApiUrl { get; set; } = "https://api.brevo.com/v3/smtp/email";
}
