using RiadNova.BackOffice.WPF.Services;

namespace RiadNova.BackOffice.WPF.ViewModels;

public class LoginViewModel : ObservableObject
{
    private string _email = "admin@riadnova.ma";
    private string _password = string.Empty;
    private string? _errorMessage;

    public ApiClient Api { get; } = new();

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public async Task<bool> LoginAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Email and password are required.";
            return false;
        }

        try
        {
            var success = await Api.LoginAsync(Email.Trim(), Password);
            if (!success)
            {
                ErrorMessage = "Invalid email or password.";
                return false;
            }

            if (!Api.Roles.Contains("Admin") && !Api.Roles.Contains("Receptionist"))
            {
                ErrorMessage = "This account is not allowed in the back-office.";
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Cannot reach the API: {ex.Message}";
            return false;
        }
    }
}
