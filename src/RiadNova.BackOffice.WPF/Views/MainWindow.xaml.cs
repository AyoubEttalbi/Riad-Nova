using System.Windows;
using RiadNova.BackOffice.WPF.Services;
using RiadNova.BackOffice.WPF.ViewModels;

namespace RiadNova.BackOffice.WPF.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(ApiClient api)
    {
        InitializeComponent();
        _viewModel = new MainViewModel(api);
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.InitializeAsync();
    }

    private void PaymentButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new PaymentWindow(_viewModel.Api, _viewModel.Reservations, _viewModel.SelectedReservation)
        {
            Owner = this
        };
        window.ShowDialog();
        if (window.PaymentRegistered && _viewModel.RefreshCommand.CanExecute(null))
            _viewModel.RefreshCommand.Execute(null);
    }

    private void CreateUser_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.NewUserPassword = NewUserPasswordBox.Password;
        if (_viewModel.CrudCommand.CanExecute("user-create"))
            _viewModel.CrudCommand.Execute("user-create");
        NewUserPasswordBox.Clear();
    }

    private void Alerts_Click(object sender, RoutedEventArgs e) => Nav.SelectedItem = AlertsTab;

    private void GoCustomers_Click(object sender, RoutedEventArgs e) => Nav.SelectedItem = CustomersTab;

    private void GoReservations_Click(object sender, RoutedEventArgs e) => Nav.SelectedItem = ReservationsTab;

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }
}
