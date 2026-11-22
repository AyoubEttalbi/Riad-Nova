namespace RiadNova.Infrastructure.Options;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "RiadNova";
    public string Audience { get; set; } = "RiadNova";
    public int ExpiryMinutes { get; set; } = 120;
}
