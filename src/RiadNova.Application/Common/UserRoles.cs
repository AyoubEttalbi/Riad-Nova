namespace RiadNova.Application.Common;

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Receptionist = "Receptionist";
    public const string Customer = "Customer";

    public static readonly string[] All = [Admin, Receptionist, Customer];
}
