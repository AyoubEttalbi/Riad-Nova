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

    private async void ChoosePhotos_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose room photos",
            Filter = "Images (*.jpg;*.jpeg;*.png;*.webp;*.gif)|*.jpg;*.jpeg;*.png;*.webp;*.gif",
            Multiselect = true
        };
        if (dialog.ShowDialog(this) == true)
            await _viewModel.UploadRoomTypePhotosAsync(dialog.FileNames);
    }

    private async void AddPhotos_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Add room photos",
            Filter = "Images (*.jpg;*.jpeg;*.png;*.webp;*.gif)|*.jpg;*.jpeg;*.png;*.webp;*.gif",
            Multiselect = true
        };
        if (dialog.ShowDialog(this) == true)
            await _viewModel.AppendRoomTypePhotosAsync(dialog.FileNames);
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        var kind = (sender as FrameworkElement)?.Tag as string ?? "reservations";
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = $"Export {kind}",
            FileName = $"{kind}-{DateTime.Now:yyyyMMdd-HHmm}",
            Filter = "Excel workbook (*.xlsx)|*.xlsx|CSV file (*.csv)|*.csv",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true)
            return;

        var format = dialog.FilterIndex == 2 || dialog.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? "csv" : "excel";
        await _viewModel.ExportAsync(kind, format, dialog.FileName);
    }

    private async void ImportCustomers_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import customers",
            Filter = "Excel or CSV (*.xlsx;*.csv)|*.xlsx;*.csv|Excel workbook (*.xlsx)|*.xlsx|CSV file (*.csv)|*.csv"
        };
        if (dialog.ShowDialog(this) != true)
            return;

        var message = await _viewModel.ImportCustomersAsync(dialog.FileName);
        MessageBox.Show(this, message, "Customer import", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }
}
