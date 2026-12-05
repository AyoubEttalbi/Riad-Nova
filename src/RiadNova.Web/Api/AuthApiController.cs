using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Infrastructure.Identity;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController(
    UserManager<ApplicationUser> userManager,
    IJwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || await userManager.IsLockedOutAsync(user))
            return Unauthorized(new { message = "Invalid email or password." });

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            return Unauthorized(new { message = "Invalid email or password." });
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        var token = jwtTokenService.CreateToken(user.Id, user.Email!, user.FullName, roles);

        return Ok(new LoginResponse(token.Token, token.ExpiresAt, user.FullName, user.Email!, roles.ToList()));
    }
}
