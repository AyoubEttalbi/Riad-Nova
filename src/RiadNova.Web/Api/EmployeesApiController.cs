using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/employees")]
[Authorize(Policy = "AdminOnly")]
public class EmployeesApiController(IEmployeeService employeeService) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<EmployeeDto>> Search([FromQuery] EmployeeFilter filter)
        => employeeService.SearchAsync(filter);

    [HttpGet("{id:guid}")]
    public Task<EmployeeDto> GetById(Guid id) => employeeService.GetByIdAsync(id);

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create([FromBody] SaveEmployeeRequest request)
    {
        var employee = await employeeService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, employee);
    }

    [HttpPut("{id:guid}")]
    public Task<EmployeeDto> Update(Guid id, [FromBody] SaveEmployeeRequest request)
        => employeeService.UpdateAsync(id, request);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await employeeService.DeleteAsync(id);
        return NoContent();
    }
}
