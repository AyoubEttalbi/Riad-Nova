using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Common;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Mappings;
using RiadNova.Domain.Entities;

namespace RiadNova.Application.Services;

public class CustomerService(IAppDbContext db) : ICustomerService
{
    public async Task<PagedResult<CustomerDto>> SearchAsync(CustomerFilter filter, CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 100 ? 10 : filter.PageSize;

        var query = db.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(customer =>
                customer.FirstName.ToLower().Contains(search) ||
                customer.LastName.ToLower().Contains(search) ||
                customer.Email.ToLower().Contains(search) ||
                customer.Phone.ToLower().Contains(search));
        }

        var total = await query.CountAsync(ct);
        var customers = await ApplySort(query, filter.SortBy, filter.SortDescending)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(customer => new { Customer = customer, Count = customer.Reservations.Count })
            .ToListAsync(ct);

        return PagedResult<CustomerDto>.Create(
            customers.Select(item => item.Customer.ToDto(item.Count)).ToList(),
            page,
            pageSize,
            total);
    }

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken ct = default)
    {
        var customers = await db.Customers.AsNoTracking()
            .OrderBy(customer => customer.LastName)
            .ThenBy(customer => customer.Id)
            .ToListAsync(ct);

        return customers.Select(customer => customer.ToDto()).ToList();
    }

    public async Task<CustomerDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Customer", id);

        var count = await db.Reservations.CountAsync(entity => entity.CustomerId == id, ct);
        return customer.ToDto(count);
    }

    public async Task<CustomerDto?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken ct = default)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.IdentityUserId == identityUserId, ct);

        if (customer is null) return null;
        var count = await db.Reservations.CountAsync(entity => entity.CustomerId == customer.Id, ct);
        return customer.ToDto(count);
    }

    public async Task<CustomerDto?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Email == email, ct);

        if (customer is null) return null;
        var count = await db.Reservations.CountAsync(entity => entity.CustomerId == customer.Id, ct);
        return customer.ToDto(count);
    }

    public async Task LinkIdentityUserAsync(Guid customerId, string identityUserId, CancellationToken ct = default)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(entity => entity.Id == customerId, ct)
            ?? throw NotFoundException.For("Customer", customerId);

        customer.IdentityUserId = identityUserId;
        await db.SaveChangesAsync(ct);
    }

    public Task<CustomerDto> CreateAsync(SaveCustomerRequest request, CancellationToken ct = default)
        => CreateAsync(request, null, ct);

    public async Task<CustomerDto> CreateAsync(SaveCustomerRequest request, string? identityUserId, CancellationToken ct = default)
    {
        Validate(request);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Customers.AnyAsync(customer => customer.Email == email, ct))
            throw new BusinessRuleException("A customer with this email already exists.");

        var customer = new Customer
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            IdentityUserId = identityUserId
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return customer.ToDto();
    }

    public async Task<CustomerDto> UpdateAsync(Guid id, SaveCustomerRequest request, CancellationToken ct = default)
    {
        Validate(request);

        var customer = await db.Customers
            .Include(entity => entity.Reservations)
            .FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Customer", id);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Customers.AnyAsync(entity => entity.Email == email && entity.Id != id, ct))
            throw new BusinessRuleException("A customer with this email already exists.");

        customer.FirstName = request.FirstName.Trim();
        customer.LastName = request.LastName.Trim();
        customer.Email = email;
        customer.Phone = request.Phone.Trim();

        await db.SaveChangesAsync(ct);
        return customer.ToDto(customer.Reservations.Count);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Customer", id);

        if (await db.Reservations.AnyAsync(reservation => reservation.CustomerId == id, ct))
            throw new BusinessRuleException("Cannot delete a customer who has reservations.");

        db.Customers.Remove(customer);
        await db.SaveChangesAsync(ct);
    }

    private static IQueryable<Customer> ApplySort(IQueryable<Customer> query, string? sortBy, bool descending)
    {
        var ordered = sortBy?.ToLowerInvariant() switch
        {
            "firstname" => descending ? query.OrderByDescending(customer => customer.FirstName) : query.OrderBy(customer => customer.FirstName),
            "email" => descending ? query.OrderByDescending(customer => customer.Email) : query.OrderBy(customer => customer.Email),
            "created" => descending ? query.OrderByDescending(customer => customer.CreatedAt) : query.OrderBy(customer => customer.CreatedAt),
            _ => descending ? query.OrderByDescending(customer => customer.LastName) : query.OrderBy(customer => customer.LastName)
        };

        return ordered
            .ThenBy(customer => customer.LastName)
            .ThenBy(customer => customer.FirstName)
            .ThenBy(customer => customer.Id);
    }

    private static void Validate(SaveCustomerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            throw new BusinessRuleException("First name and last name are required.");
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new BusinessRuleException("A valid email is required.");
    }
}
