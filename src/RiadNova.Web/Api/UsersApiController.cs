using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Infrastructure.Identity;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "AdminOnly")]
public class UsersApiController(
    UserManager<ApplicationUser> userManager,
    ICustomerService customerService,
    IEmployeeService employeeService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        if (!UserRoles.All.Contains(request.Role, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Invalid role." });

        var email = request.Email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(email) is not null
            || await customerService.GetByEmailAsync(email) is not null
            || await employeeService.ExistsByEmailAsync(email))
        {
            return Conflict(new { message = "A user or profile with this email already exists." });
        }

        var role = UserRoles.All.First(value => value.Equals(request.Role, StringComparison.OrdinalIgnoreCase));
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = $"{request.FirstName.Trim()} {request.LastName.Trim()}".Trim(),
            EmailConfirmed = true
        };

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(new { errors = created.Errors.Select(error => error.Description) });

        try
        {
            var assigned = await userManager.AddToRoleAsync(user, role);
            if (!assigned.Succeeded)
                throw new InvalidOperationException(string.Join("; ", assigned.Errors.Select(error => error.Description)));

            if (role == UserRoles.Customer)
            {
                await customerService.CreateAsync(
                    new SaveCustomerRequest(request.FirstName.Trim(), request.LastName.Trim(), email, request.Phone ?? string.Empty),
                    user.Id);
            }
            else
            {
                await employeeService.CreateAsync(new SaveEmployeeRequest(
                    request.FirstName.Trim(),
                    request.LastName.Trim(),
                    email,
                    role == UserRoles.Admin ? "Manager" : "Receptionist",
                    DateOnly.FromDateTime(DateTime.UtcNow),
                    true),
                    user.Id);
            }
        }
        catch (Exception ex)
        {
            var rolledBack = await userManager.DeleteAsync(user);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Profile creation failed; the account was rolled back.", detail = ex.Message });
        }

        return StatusCode(StatusCodes.Status201Created, new { user.Id, user.Email, Role = role });
    }

}
