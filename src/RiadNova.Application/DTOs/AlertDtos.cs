namespace RiadNova.Application.DTOs;

public record AlertDto(
    string Category,
    string Title,
    string Message,
    string Severity,
    DateTime CreatedAt,
    string? Reference = null);
