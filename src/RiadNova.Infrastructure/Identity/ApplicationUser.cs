using Microsoft.AspNetCore.Identity;

namespace RiadNova.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
