using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/customers")]
[Authorize(Policy = "StaffOnly")]
public class CustomersApiController(ICustomerService customerService) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<CustomerDto>> Search([FromQuery] CustomerFilter filter)
        => customerService.SearchAsync(filter);

    [HttpGet("all")]
    public Task<IReadOnlyList<CustomerDto>> GetAll() => customerService.GetAllAsync();

    [HttpGet("{id:guid}")]
    public Task<CustomerDto> GetById(Guid id) => customerService.GetByIdAsync(id);

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] SaveCustomerRequest request)
    {
        var customer = await customerService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }

    [HttpPut("{id:guid}")]
    public Task<CustomerDto> Update(Guid id, [FromBody] SaveCustomerRequest request)
        => customerService.UpdateAsync(id, request);

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await customerService.DeleteAsync(id);
        return NoContent();
    }
}
