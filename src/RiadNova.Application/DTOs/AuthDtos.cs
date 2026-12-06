using System.ComponentModel.DataAnnotations;

namespace RiadNova.Application.DTOs;

public record LoginRequest(string Email, string Password);

public record LoginResponse(
    string Token,
    DateTime ExpiresAt,
    string FullName,
    string Email,
    IReadOnlyList<string> Roles);

public record RegisterRequest(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string Password);

public record CreateUserRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required] string FirstName,
    [Required] string LastName,
    [Required] string Role,
    string? Phone = null);
