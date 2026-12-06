namespace RiadNova.Application.DTOs;

public record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Position,
    DateOnly HireDate,
    bool IsActive);

public record SaveEmployeeRequest(
    string FirstName,
    string LastName,
    string Email,
    string Position,
    DateOnly HireDate,
    bool IsActive);

public record EmployeeFilter(string? Search = null, int Page = 1, int PageSize = 10, string? SortBy = null, bool SortDescending = false);
