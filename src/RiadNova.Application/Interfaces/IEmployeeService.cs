using RiadNova.Application.Common;
using RiadNova.Application.DTOs;

namespace RiadNova.Application.Interfaces;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> SearchAsync(EmployeeFilter filter, CancellationToken ct = default);
    Task<EmployeeDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default);
    Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken ct = default);
    Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, string? identityUserId, CancellationToken ct = default);
    Task<EmployeeDto> UpdateAsync(Guid id, SaveEmployeeRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
