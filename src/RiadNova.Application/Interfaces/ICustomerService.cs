using RiadNova.Application.Common;
using RiadNova.Application.DTOs;

namespace RiadNova.Application.Interfaces;

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> SearchAsync(CustomerFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken ct = default);
    Task<CustomerDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<CustomerDto?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken ct = default);
    Task<CustomerDto?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task LinkIdentityUserAsync(Guid customerId, string identityUserId, CancellationToken ct = default);
    Task<CustomerDto> CreateAsync(SaveCustomerRequest request, CancellationToken ct = default);
    Task<CustomerDto> CreateAsync(SaveCustomerRequest request, string? identityUserId, CancellationToken ct = default);
    Task<CustomerDto> UpdateAsync(Guid id, SaveCustomerRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
