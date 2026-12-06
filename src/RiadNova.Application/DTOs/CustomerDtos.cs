namespace RiadNova.Application.DTOs;

public record CustomerDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    DateTime CreatedAt,
    int ReservationCount);

public record SaveCustomerRequest(string FirstName, string LastName, string Email, string Phone);

public record CustomerFilter(string? Search = null, int Page = 1, int PageSize = 10, string? SortBy = null, bool SortDescending = false);
