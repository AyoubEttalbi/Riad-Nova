namespace RiadNova.Application.Interfaces;

public record JwtTokenResult(string Token, DateTime ExpiresAt);

public interface IJwtTokenService
{
    JwtTokenResult CreateToken(string userId, string email, string fullName, IEnumerable<string> roles);
}
