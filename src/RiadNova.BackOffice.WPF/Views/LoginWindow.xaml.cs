using System.Windows;
using RiadNova.BackOffice.WPF.ViewModels;

namespace RiadNova.BackOffice.WPF.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        LoginButton.IsEnabled = false;
        _viewModel.Password = PasswordInput.Password;

        try
        {
            if (!await _viewModel.LoginAsync())
                return;

            var mainWindow = new MainWindow(_viewModel.Api);
            mainWindow.Show();
            Close();
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }
}
