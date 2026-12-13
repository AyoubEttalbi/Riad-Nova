using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Common;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Mappings;
using RiadNova.Domain.Entities;

namespace RiadNova.Application.Services;

public class EmployeeService(IAppDbContext db) : IEmployeeService
{
    public async Task<PagedResult<EmployeeDto>> SearchAsync(EmployeeFilter filter, CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 100 ? 10 : filter.PageSize;

        var query = db.Employees.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(employee =>
                employee.FirstName.ToLower().Contains(search) ||
                employee.LastName.ToLower().Contains(search) ||
                employee.Email.ToLower().Contains(search) ||
                employee.Position.ToLower().Contains(search));
        }

        var total = await query.CountAsync(ct);
        var employees = await ApplySort(query, filter.SortBy, filter.SortDescending)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return PagedResult<EmployeeDto>.Create(
            employees.Select(employee => employee.ToDto()).ToList(),
            page,
            pageSize,
            total);
    }

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default)
        => db.Employees.AnyAsync(employee => employee.Email == email, ct);

    public async Task<EmployeeDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var employee = await db.Employees.AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Employee", id);

        return employee.ToDto();
    }

    public Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken ct = default)
        => CreateAsync(request, null, ct);

    public async Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, string? identityUserId, CancellationToken ct = default)
    {
        Validate(request);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Employees.AnyAsync(employee => employee.Email == email, ct))
            throw new BusinessRuleException("An employee with this email already exists.");

        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Position = request.Position.Trim(),
            HireDate = request.HireDate,
            IsActive = request.IsActive,
            IdentityUserId = identityUserId
        };

        db.Employees.Add(employee);
        await db.SaveChangesAsync(ct);
        return employee.ToDto();
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, SaveEmployeeRequest request, CancellationToken ct = default)
    {
        Validate(request);

        var employee = await db.Employees.FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Employee", id);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Employees.AnyAsync(entity => entity.Email == email && entity.Id != id, ct))
            throw new BusinessRuleException("An employee with this email already exists.");

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = email;
        employee.Position = request.Position.Trim();
        employee.HireDate = request.HireDate;
        employee.IsActive = request.IsActive;

        await db.SaveChangesAsync(ct);
        return employee.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Employee", id);

        db.Employees.Remove(employee);
        await db.SaveChangesAsync(ct);
    }

    private static IQueryable<Employee> ApplySort(IQueryable<Employee> query, string? sortBy, bool descending)
    {
        var ordered = sortBy?.ToLowerInvariant() switch
        {
            "firstname" => descending ? query.OrderByDescending(employee => employee.FirstName) : query.OrderBy(employee => employee.FirstName),
            "position" => descending ? query.OrderByDescending(employee => employee.Position) : query.OrderBy(employee => employee.Position),
            "hiredate" => descending ? query.OrderByDescending(employee => employee.HireDate) : query.OrderBy(employee => employee.HireDate),
            "active" => descending ? query.OrderByDescending(employee => employee.IsActive) : query.OrderBy(employee => employee.IsActive),
            "created" => descending ? query.OrderByDescending(employee => employee.CreatedAt) : query.OrderBy(employee => employee.CreatedAt),
            _ => descending ? query.OrderByDescending(employee => employee.LastName) : query.OrderBy(employee => employee.LastName)
        };

        return ordered.ThenBy(employee => employee.LastName).ThenBy(employee => employee.Id);
    }

    private static void Validate(SaveEmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            throw new BusinessRuleException("First name and last name are required.");
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new BusinessRuleException("A valid email is required.");
        if (request.HireDate > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new BusinessRuleException("Hire date cannot be in the future.");
    }
}
