using System.Collections.ObjectModel;
using System.IO;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.BackOffice.WPF.Services;
using RiadNova.Domain.Enums;

namespace RiadNova.BackOffice.WPF.ViewModels;

public class MainViewModel : ObservableObject
{
    private DashboardStatsDto? _stats;
    private string _statusMessage = "Ready";
    private bool _isBusy;
    private ReservationDto? _selectedReservation;
    private CustomerDto? _selectedCustomer;
    private EmployeeDto? _selectedEmployee;

    public MainViewModel(ApiClient api)
    {
        Api = api;
        RefreshCommand = new AsyncRelayCommand(InitializeAsync, onError: ReportError);
        CheckInCommand = new AsyncRelayCommand(CheckInAsync,
            () => SelectedReservation is { Status: ReservationStatus.Confirmed }, ReportError);
        CheckOutCommand = new AsyncRelayCommand(CheckOutAsync,
            () => SelectedReservation is { Status: ReservationStatus.CheckedIn }, ReportError);
        CancelReservationCommand = new AsyncRelayCommand(CancelReservationAsync,
            () => SelectedReservation is { Status: ReservationStatus.Pending or ReservationStatus.Confirmed }, ReportError);
        DownloadVoucherCommand = new AsyncRelayCommand(DownloadVoucherAsync,
            () => SelectedReservation is not null, ReportError);
        ExportReservationsCommand = new AsyncRelayCommand(ExportReservationsAsync, onError: ReportError);
        ExportCustomersCommand = new AsyncRelayCommand(ExportCustomersAsync, onError: ReportError);
    }

    public ApiClient Api { get; }
    public string UserName => Api.FullName ?? "Back-office";
    public string Role => string.Join(", ", Api.Roles);

    public ObservableCollection<ReservationDto> Reservations { get; } = [];
    public ObservableCollection<RoomDto> Rooms { get; } = [];
    public ObservableCollection<CustomerDto> Customers { get; } = [];
    public ObservableCollection<EmployeeDto> Employees { get; } = [];
    public ObservableCollection<AlertDto> Alerts { get; } = [];

    public ReservationDto? SelectedReservation
    {
        get => _selectedReservation;
        set
        {
            if (SetProperty(ref _selectedReservation, value))
            {
                CheckInCommand.RaiseCanExecuteChanged();
                CheckOutCommand.RaiseCanExecuteChanged();
                CancelReservationCommand.RaiseCanExecuteChanged();
                DownloadVoucherCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public CustomerDto? SelectedCustomer
    {
        get => _selectedCustomer;
        set => SetProperty(ref _selectedCustomer, value);
    }

    public EmployeeDto? SelectedEmployee
    {
        get => _selectedEmployee;
        set => SetProperty(ref _selectedEmployee, value);
    }

    public DashboardStatsDto? Stats
    {
        get => _stats;
        private set => SetProperty(ref _stats, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
                RefreshCommand.RaiseCanExecuteChanged();
        }
    }

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand CheckInCommand { get; }
    public AsyncRelayCommand CheckOutCommand { get; }
    public AsyncRelayCommand CancelReservationCommand { get; }
    public AsyncRelayCommand DownloadVoucherCommand { get; }
    public AsyncRelayCommand ExportReservationsCommand { get; }
    public AsyncRelayCommand ExportCustomersCommand { get; }

    private void ReportError(Exception ex) => StatusMessage = $"Error: {ex.Message}";

    public async Task InitializeAsync()
    {
        IsBusy = true;
        StatusMessage = "Loading data...";

        try
        {
            Stats = await Api.GetAsync<DashboardStatsDto>("api/dashboard");

            var reservations = await Api.GetAsync<PagedResult<ReservationDto>>("api/reservations?page=1&pageSize=100");
            Reservations.Clear();
            if (reservations is not null)
                foreach (var reservation in reservations.Items)
                    Reservations.Add(reservation);

            var rooms = await Api.GetAsync<PagedResult<RoomDto>>("api/rooms?page=1&pageSize=100");
            Rooms.Clear();
            if (rooms is not null)
                foreach (var room in rooms.Items)
                    Rooms.Add(room);

            var customers = await Api.GetAsync<PagedResult<CustomerDto>>("api/customers?page=1&pageSize=100");
            Customers.Clear();
            if (customers is not null)
                foreach (var customer in customers.Items)
                    Customers.Add(customer);

            var employees = await Api.GetAsync<PagedResult<EmployeeDto>>("api/employees?page=1&pageSize=100");
            Employees.Clear();
            if (employees is not null)
                foreach (var employee in employees.Items)
                    Employees.Add(employee);

            var alerts = await Api.GetAsync<List<AlertDto>>("api/alerts");
            Alerts.Clear();
            if (alerts is not null)
                foreach (var alert in alerts)
                    Alerts.Add(alert);

            StatusMessage = $"Data refreshed: {Reservations.Count} reservations, {Rooms.Count} rooms, {Customers.Count} customers, {Alerts.Count} alerts.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CheckInAsync()
    {
        if (SelectedReservation is null) return;
        try
        {
            IsBusy = true;
            await Api.PatchAsync<ReservationDto>($"api/reservations/{SelectedReservation.Id}/status", new { status = ReservationStatus.CheckedIn });
            StatusMessage = $"Reservation {SelectedReservation.Reference} marked as CheckedIn.";
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Check-in failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CheckOutAsync()
    {
        if (SelectedReservation is null) return;
        try
        {
            IsBusy = true;
            await Api.PatchAsync<ReservationDto>($"api/reservations/{SelectedReservation.Id}/status", new { status = ReservationStatus.CheckedOut });
            StatusMessage = $"Reservation {SelectedReservation.Reference} marked as CheckedOut.";
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Check-out failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CancelReservationAsync()
    {
        if (SelectedReservation is null) return;
        try
        {
            IsBusy = true;
            await Api.PostNoResultAsync($"api/reservations/{SelectedReservation.Id}/cancel");
            StatusMessage = $"Reservation {SelectedReservation.Reference} cancelled.";
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Cancellation failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DownloadVoucherAsync()
    {
        if (SelectedReservation is null) return;
        try
        {
            IsBusy = true;
            var bytes = await Api.GetBytesAsync($"api/documents/reservations/{SelectedReservation.Id}/pdf");
            var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (!Directory.Exists(downloads)) Directory.CreateDirectory(downloads);
            var filename = Path.Combine(downloads, $"reservation-{SelectedReservation.Reference}.pdf");
            await File.WriteAllBytesAsync(filename, bytes);
            StatusMessage = $"Voucher PDF saved to: {filename}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"PDF download failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExportReservationsAsync()
    {
        try
        {
            IsBusy = true;
            var bytes = await Api.GetBytesAsync("api/exports/reservations?format=excel");
            var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (!Directory.Exists(downloads)) Directory.CreateDirectory(downloads);
            var filename = Path.Combine(downloads, $"reservations-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx");
            await File.WriteAllBytesAsync(filename, bytes);
            StatusMessage = $"Export saved to: {filename}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExportCustomersAsync()
    {
        try
        {
            IsBusy = true;
            var bytes = await Api.GetBytesAsync("api/exports/customers?format=excel");
            var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (!Directory.Exists(downloads)) Directory.CreateDirectory(downloads);
            var filename = Path.Combine(downloads, $"customers-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx");
            await File.WriteAllBytesAsync(filename, bytes);
            StatusMessage = $"Export saved to: {filename}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
