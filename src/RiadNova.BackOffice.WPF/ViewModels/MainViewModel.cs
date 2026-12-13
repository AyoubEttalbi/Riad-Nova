using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.BackOffice.WPF.Services;
using RiadNova.Domain.Enums;

namespace RiadNova.BackOffice.WPF.ViewModels;

public record RoomTypePhotoPreview(string Url, bool IsCover, int Index)
{
    public string CoverCommandName => IsCover ? "Cover photo" : $"Make photo {Index + 1} the cover";
}

public class MainViewModel : ObservableObject
{
    private DashboardStatsDto? _stats;
    private string _statusMessage = "Ready";
    private bool _isBusy;
    private bool _suppressFormPopulation;
    private ReservationDto? _selectedReservation;
    private CustomerDto? _selectedCustomer;
    private EmployeeDto? _selectedEmployee;
    private string _reservationSort = "created";
    private string _roomSort = "number";
    private bool _reservationDescending = true;
    private bool _roomDescending = true;
    private int _reservationPage = 1;
    private int _roomPage = 1;
    private int _reservationTotalPages = 1;
    private int _roomTotalPages = 1;
    private RoomDto? _selectedRoom;
    private RoomTypeDto? _selectedRoomType;
    private string _newCustomerFirstName = string.Empty;
    private string _newCustomerLastName = string.Empty;
    private string _newCustomerEmail = string.Empty;
    private string _newCustomerPhone = string.Empty;
    private string _newEmployeeFirstName = string.Empty;
    private string _newEmployeeLastName = string.Empty;
    private string _newEmployeeEmail = string.Empty;
    private string _newEmployeePosition = string.Empty;
    private DateTime? _newEmployeeHireDate = DateTime.Today;
    private bool _newEmployeeIsActive = true;
    private string _newRoomNumber = string.Empty;
    private int _newRoomFloor;
    private Guid _newRoomTypeId;
    private RoomStatus _newRoomStatus = RoomStatus.Available;
    private string _newRoomTypeName = string.Empty;
    private string _newRoomTypeDescription = string.Empty;
    private decimal _newRoomTypePrice;
    private int _newRoomTypeCapacity = 1;
    private string _newRoomTypeImageUrls = string.Empty;
    private string _newUserEmail = string.Empty;
    private string _newUserPassword = string.Empty;
    private string _newUserFirstName = string.Empty;
    private string _newUserLastName = string.Empty;
    private string _newUserRole = UserRoles.Customer;
    private string _newUserPhone = string.Empty;
    private string _reservationSearch = string.Empty;
    private string _roomSearch = string.Empty;
    private string _customerSearch = string.Empty;
    private string _employeeSearch = string.Empty;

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
        ApplyReservationSortCommand = new AsyncRelayCommand(ApplyReservationSortAsync, onError: ReportError);
        ApplyRoomSortCommand = new AsyncRelayCommand(ApplyRoomSortAsync, onError: ReportError);
        NextReservationPageCommand = new AsyncRelayCommand(
            () => GoToReservationPage(ReservationPage + 1), () => ReservationPage < ReservationTotalPages, ReportError);
        PreviousReservationPageCommand = new AsyncRelayCommand(
            () => GoToReservationPage(ReservationPage - 1), () => ReservationPage > 1, ReportError);
        NextRoomPageCommand = new AsyncRelayCommand(
            () => GoToRoomPage(RoomPage + 1), () => RoomPage < RoomTotalPages, ReportError);
        PreviousRoomPageCommand = new AsyncRelayCommand(
            () => GoToRoomPage(RoomPage - 1), () => RoomPage > 1, ReportError);
        CrudCommand = new ParameterRelayCommand(CrudAsync, onError: ReportError);
        NewFormCommand = new ParameterRelayCommand(parameter =>
        {
            StartNewForm(parameter?.ToString());
            return Task.CompletedTask;
        }, onError: ReportError);
        MakeCoverCommand = new ParameterRelayCommand(parameter =>
        {
            MakeCover(parameter);
            return Task.CompletedTask;
        }, onError: ReportError);

        CollectionViewSource.GetDefaultView(Reservations).Filter = item => item is ReservationDto r
            && Matches(ReservationSearch, r.Reference, r.CustomerName, r.Status.ToString());
        CollectionViewSource.GetDefaultView(Rooms).Filter = item => item is RoomDto r
            && Matches(RoomSearch, r.Number, r.RoomTypeName, r.Status.ToString());
        CollectionViewSource.GetDefaultView(Customers).Filter = item => item is CustomerDto c
            && Matches(CustomerSearch, c.FirstName, c.LastName, c.Email, c.Phone);
        CollectionViewSource.GetDefaultView(Employees).Filter = item => item is EmployeeDto e
            && Matches(EmployeeSearch, e.FirstName, e.LastName, e.Email, e.Position);
    }

    private static bool Matches(string search, params string?[] fields)
        => string.IsNullOrWhiteSpace(search)
           || fields.Any(f => f?.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) == true);

    private static void RefreshView(System.Collections.IEnumerable source)
        => CollectionViewSource.GetDefaultView(source).Refresh();

    public string ReservationSearch
    {
        get => _reservationSearch;
        set { if (SetProperty(ref _reservationSearch, value)) RefreshView(Reservations); }
    }

    public string RoomSearch
    {
        get => _roomSearch;
        set { if (SetProperty(ref _roomSearch, value)) RefreshView(Rooms); }
    }

    public string CustomerSearch
    {
        get => _customerSearch;
        set { if (SetProperty(ref _customerSearch, value)) RefreshView(Customers); }
    }

    public string EmployeeSearch
    {
        get => _employeeSearch;
        set { if (SetProperty(ref _employeeSearch, value)) RefreshView(Employees); }
    }

    public string FirstName => (Api.FullName ?? "there").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";

    public string Greeting => DateTime.Now.Hour switch
    {
        < 12 => $"Good morning, {FirstName}",
        < 18 => $"Good afternoon, {FirstName}",
        _ => $"Good evening, {FirstName}"
    };

    public string TodayText => DateTime.Today.ToString("ddd, dd MMM yyyy", CultureInfo.GetCultureInfo("en-US"));

    public int OtherRooms => Stats is null ? 0 : Math.Max(0, Stats.TotalRooms - Stats.AvailableRooms - Stats.OccupiedRooms);

    public string OccupancyText => $"{OccupancyRate:0}%";

    public double NotPendingRate => Stats is { TotalReservations: > 0 }
        ? 100.0 * (Stats.TotalReservations - Stats.PendingReservations) / Stats.TotalReservations
        : 0;

    public double OccupancyFraction => OccupancyRate / 100.0;
    public double NotPendingFraction => NotPendingRate / 100.0;
    public int NotPendingCount => Stats is null ? 0 : Stats.TotalReservations - Stats.PendingReservations;

    private decimal _topRateValue;
    public decimal TopRateValue { get => _topRateValue; private set => SetProperty(ref _topRateValue, value); }

    public double OtherRoomsRate => Stats is { TotalRooms: > 0 } ? 100.0 * OtherRooms / Stats.TotalRooms : 0;

    public string RevenueChipText => $"Paid since {new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).ToString("d MMM", CultureInfo.GetCultureInfo("en-US"))}";

    public ObservableCollection<BarItem> RateBars { get; } = [];
    public ObservableCollection<CustomerDto> TopGuests { get; } = [];

    private string _topRateText = string.Empty;
    public string TopRateText { get => _topRateText; private set => SetProperty(ref _topRateText, value); }

    private int _extraGuests;
    public int ExtraGuests { get => _extraGuests; private set => SetProperty(ref _extraGuests, value); }

    private AlertDto? _topAlert;
    public AlertDto? TopAlert { get => _topAlert; private set => SetProperty(ref _topAlert, value); }

    private void UpdateBento()
    {
        var types = RoomTypes.Where(t => t.IsActive).OrderBy(t => t.BasePrice).ToList();
        if (types.Count == 0)
            types = RoomTypes.OrderBy(t => t.BasePrice).ToList();
        var max = types.Count > 0 ? types.Max(t => t.BasePrice) : 0m;
        var top = types.LastOrDefault();
        RateBars.Clear();
        foreach (var type in types)
        {
            var height = max > 0 ? Math.Max(6, (double)(type.BasePrice / max) * 96) : 6;
            RateBars.Add(new BarItem(type.Name, type.BasePrice, height, ReferenceEquals(type, top),
                $"{type.Name}: {type.BasePrice:N0} MAD / night, up to {type.Capacity} guests"));
        }
        TopRateValue = top?.BasePrice ?? 0m;
        TopRateText = top is null ? "No room types yet" : $"{top.Name} is the top rate";

        TopGuests.Clear();
        foreach (var guest in Customers.OrderByDescending(c => c.ReservationCount).ThenBy(c => c.LastName).Take(5))
            TopGuests.Add(guest);
        ExtraGuests = Math.Max(0, (Stats?.TotalCustomers ?? Customers.Count) - TopGuests.Count);

        TopAlert = Alerts
            .OrderBy(a => a.Severity switch { "Urgent" => 0, "Warning" => 1, _ => 2 })
            .ThenByDescending(a => a.CreatedAt)
            .FirstOrDefault();

        OnPropertyChanged(nameof(NotPendingRate));
        OnPropertyChanged(nameof(OtherRoomsRate));
        OnPropertyChanged(nameof(OccupancyFraction));
        OnPropertyChanged(nameof(NotPendingFraction));
        OnPropertyChanged(nameof(NotPendingCount));
    }

    public ApiClient Api { get; }
    public string UserName => Api.FullName ?? "Back-office";
    public string Role => string.Join(", ", Api.Roles);

    public ObservableCollection<ReservationDto> Reservations { get; } = [];
    public ObservableCollection<RoomDto> Rooms { get; } = [];
    public ObservableCollection<CustomerDto> Customers { get; } = [];
    public ObservableCollection<EmployeeDto> Employees { get; } = [];
    public ObservableCollection<AlertDto> Alerts { get; } = [];
    public ObservableCollection<RoomTypeDto> RoomTypes { get; } = [];
    public string[] RoleOptions => UserRoles.All;
    public Array RoomStatusOptions => Enum.GetValues<RoomStatus>();
    public bool IsAdmin => Api.Roles.Contains(UserRoles.Admin);
    public Action? OpenPayment { get; set; }

    public string[] ReservationSortOptions => ["created", "reference", "checkin", "checkout", "status", "total"];
    public string[] RoomSortOptions => ["number", "floor", "status", "type", "price"];

    public string ReservationSort
    {
        get => _reservationSort;
        set => SetProperty(ref _reservationSort, value);
    }

    public string RoomSort
    {
        get => _roomSort;
        set => SetProperty(ref _roomSort, value);
    }

    public bool ReservationSortDescending
    {
        get => _reservationDescending;
        set => SetProperty(ref _reservationDescending, value);
    }

    public bool RoomSortDescending
    {
        get => _roomDescending;
        set => SetProperty(ref _roomDescending, value);
    }

    public int ReservationPage
    {
        get => _reservationPage;
        private set
        {
            if (SetProperty(ref _reservationPage, value))
            {
                OnPropertyChanged(nameof(ReservationPageInfo));
                NextReservationPageCommand.RaiseCanExecuteChanged();
                PreviousReservationPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int RoomPage
    {
        get => _roomPage;
        private set
        {
            if (SetProperty(ref _roomPage, value))
            {
                OnPropertyChanged(nameof(RoomPageInfo));
                NextRoomPageCommand.RaiseCanExecuteChanged();
                PreviousRoomPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int ReservationTotalPages
    {
        get => _reservationTotalPages;
        private set
        {
            if (SetProperty(ref _reservationTotalPages, value))
            {
                OnPropertyChanged(nameof(ReservationPageInfo));
                NextReservationPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int RoomTotalPages
    {
        get => _roomTotalPages;
        private set
        {
            if (SetProperty(ref _roomTotalPages, value))
            {
                OnPropertyChanged(nameof(RoomPageInfo));
                NextRoomPageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string ReservationPageInfo => $"Page {ReservationPage} / {ReservationTotalPages}";
    public string RoomPageInfo => $"Page {RoomPage} / {RoomTotalPages}";

    public double OccupancyRate => Stats is { TotalRooms: > 0 }
        ? 100.0 * Stats.OccupiedRooms / Stats.TotalRooms
        : 0;

    public double AvailabilityRate => Stats is { TotalRooms: > 0 }
        ? 100.0 * Stats.AvailableRooms / Stats.TotalRooms
        : 0;

    public double PendingRate => Stats is { TotalReservations: > 0 }
        ? 100.0 * Stats.PendingReservations / Stats.TotalReservations
        : 0;

    public RoomDto? SelectedRoom
    {
        get => _selectedRoom;
        set
        {
            if (!SetProperty(ref _selectedRoom, value))
                return;
            OnPropertyChanged(nameof(RoomFormTitle));
            OnPropertyChanged(nameof(IsRoomSelected));
            if (value is not null && !_suppressFormPopulation)
            {
                NewRoomNumber = value.Number;
                NewRoomFloor = value.Floor;
                NewRoomTypeId = value.RoomTypeId;
                NewRoomStatus = value.Status;
            }
        }
    }

    public RoomTypeDto? SelectedRoomType
    {
        get => _selectedRoomType;
        set
        {
            if (!SetProperty(ref _selectedRoomType, value))
                return;
            OnPropertyChanged(nameof(RoomTypeFormTitle));
            OnPropertyChanged(nameof(IsRoomTypeSelected));
            if (value is not null && !_suppressFormPopulation)
            {
                NewRoomTypeName = value.Name;
                NewRoomTypeDescription = value.Description;
                NewRoomTypePrice = value.BasePrice;
                NewRoomTypeCapacity = value.Capacity;
                NewRoomTypeImageUrls = string.Join(", ", value.Images);
            }
        }
    }

    public string NewCustomerFirstName { get => _newCustomerFirstName; set => SetProperty(ref _newCustomerFirstName, value); }
    public string NewCustomerLastName { get => _newCustomerLastName; set => SetProperty(ref _newCustomerLastName, value); }
    public string NewCustomerEmail { get => _newCustomerEmail; set => SetProperty(ref _newCustomerEmail, value); }
    public string NewCustomerPhone { get => _newCustomerPhone; set => SetProperty(ref _newCustomerPhone, value); }

    public string NewEmployeeFirstName { get => _newEmployeeFirstName; set => SetProperty(ref _newEmployeeFirstName, value); }
    public string NewEmployeeLastName { get => _newEmployeeLastName; set => SetProperty(ref _newEmployeeLastName, value); }
    public string NewEmployeeEmail { get => _newEmployeeEmail; set => SetProperty(ref _newEmployeeEmail, value); }
    public string NewEmployeePosition { get => _newEmployeePosition; set => SetProperty(ref _newEmployeePosition, value); }
    public DateTime? NewEmployeeHireDate { get => _newEmployeeHireDate; set => SetProperty(ref _newEmployeeHireDate, value); }
    public bool NewEmployeeIsActive { get => _newEmployeeIsActive; set => SetProperty(ref _newEmployeeIsActive, value); }

    public string NewRoomNumber { get => _newRoomNumber; set => SetProperty(ref _newRoomNumber, value); }
    public int NewRoomFloor { get => _newRoomFloor; set => SetProperty(ref _newRoomFloor, value); }
    public Guid NewRoomTypeId { get => _newRoomTypeId; set => SetProperty(ref _newRoomTypeId, value); }
    public RoomStatus NewRoomStatus { get => _newRoomStatus; set => SetProperty(ref _newRoomStatus, value); }

    public string NewRoomTypeName { get => _newRoomTypeName; set => SetProperty(ref _newRoomTypeName, value); }
    public string NewRoomTypeDescription { get => _newRoomTypeDescription; set => SetProperty(ref _newRoomTypeDescription, value); }
    public decimal NewRoomTypePrice { get => _newRoomTypePrice; set => SetProperty(ref _newRoomTypePrice, value); }
    public int NewRoomTypeCapacity { get => _newRoomTypeCapacity; set => SetProperty(ref _newRoomTypeCapacity, value); }
    public string NewRoomTypeImageUrls
    {
        get => _newRoomTypeImageUrls;
        set
        {
            if (SetProperty(ref _newRoomTypeImageUrls, value))
                OnPropertyChanged(nameof(RoomTypePhotoPreviews));
        }
    }

    public IReadOnlyList<RoomTypePhotoPreview> RoomTypePhotoPreviews => SplitImageEntries(NewRoomTypeImageUrls)
        .Select((entry, index) => new { Entry = entry, Index = index })
        .Select(item => new { item.Index, Url = ToDisplayUrl(item.Entry) })
        .Where(item => item.Url is not null)
        .Select(item => new RoomTypePhotoPreview(item.Url!, item.Index == 0, item.Index))
        .ToList();

    private static string[] SplitImageEntries(string value) => value
        .Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private string? ToDisplayUrl(string entry)
    {
        if (Uri.TryCreate(entry, UriKind.Absolute, out var absolute))
            return absolute.IsFile ? (File.Exists(absolute.LocalPath) ? absolute.AbsoluteUri : null) : absolute.AbsoluteUri;
        if (entry.StartsWith('/'))
            return new Uri(Api.BaseAddress, entry).AbsoluteUri;
        return null;
    }

    private static bool IsLocalFile(string entry)
        => Path.IsPathFullyQualified(entry) && File.Exists(entry);

    public Task UploadRoomTypePhotosAsync(IReadOnlyList<string> paths) => UploadPhotosAsync(paths, append: false);

    public Task AppendRoomTypePhotosAsync(IReadOnlyList<string> paths) => UploadPhotosAsync(paths, append: true);

    private async Task UploadPhotosAsync(IReadOnlyList<string> paths, bool append)
    {
        if (paths.Count == 0)
            return;

        IsBusy = true;
        try
        {
            StatusMessage = $"Uploading {paths.Count} photo(s)...";
            var urls = await Api.UploadImagesAsync("api/room-types/images", paths);
            if (urls.Count == 0)
            {
                StatusMessage = "Upload returned no URLs; photos unchanged.";
                return;
            }
            var entries = append || SelectedRoomType is null
                ? SplitImageEntries(NewRoomTypeImageUrls).Concat(urls)
                : urls;
            NewRoomTypeImageUrls = string.Join(", ", entries);
            StatusMessage = $"{urls.Count} photo(s) {(append ? "added" : "uploaded")}. Click {(SelectedRoomType is null ? "Add type" : "Update")} to save them.";
        }
        catch (Exception ex)
        {
            ReportError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task UploadLocalPhotoPathsAsync()
    {
        var entries = SplitImageEntries(NewRoomTypeImageUrls);
        var local = entries.Where(IsLocalFile).ToList();
        if (local.Count == 0)
            return;

        StatusMessage = $"Uploading {local.Count} photo(s) from this PC...";
        var urls = await Api.UploadImagesAsync("api/room-types/images", local);
        var map = local.Zip(urls).ToDictionary(pair => pair.First, pair => pair.Second);
        NewRoomTypeImageUrls = string.Join(", ", entries.Select(entry => map.TryGetValue(entry, out var url) ? url : entry));
    }

    private void MakeCover(object? parameter)
    {
        if (parameter is not int index || index <= 0)
            return;
        var entries = SplitImageEntries(NewRoomTypeImageUrls);
        if (index >= entries.Length)
            return;

        var selected = entries[index];
        var reordered = new[] { selected }.Concat(entries.Where((_, position) => position != index));
        NewRoomTypeImageUrls = string.Join(", ", reordered);
        StatusMessage = "Cover photo changed. Click Update to save.";
    }

    public string NewUserEmail { get => _newUserEmail; set => SetProperty(ref _newUserEmail, value); }
    public string NewUserPassword { get => _newUserPassword; set => SetProperty(ref _newUserPassword, value); }
    public string NewUserFirstName { get => _newUserFirstName; set => SetProperty(ref _newUserFirstName, value); }
    public string NewUserLastName { get => _newUserLastName; set => SetProperty(ref _newUserLastName, value); }
    public string NewUserRole { get => _newUserRole; set => SetProperty(ref _newUserRole, value); }
    public string NewUserPhone { get => _newUserPhone; set => SetProperty(ref _newUserPhone, value); }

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
        set
        {
            if (!SetProperty(ref _selectedCustomer, value))
                return;
            OnPropertyChanged(nameof(CustomerFormTitle));
            OnPropertyChanged(nameof(IsCustomerSelected));
            if (value is not null && !_suppressFormPopulation)
            {
                NewCustomerFirstName = value.FirstName;
                NewCustomerLastName = value.LastName;
                NewCustomerEmail = value.Email;
                NewCustomerPhone = value.Phone;
            }
        }
    }

    public EmployeeDto? SelectedEmployee
    {
        get => _selectedEmployee;
        set
        {
            if (!SetProperty(ref _selectedEmployee, value))
                return;
            OnPropertyChanged(nameof(EmployeeFormTitle));
            OnPropertyChanged(nameof(IsEmployeeSelected));
            if (value is not null && !_suppressFormPopulation)
            {
                NewEmployeeFirstName = value.FirstName;
                NewEmployeeLastName = value.LastName;
                NewEmployeeEmail = value.Email;
                NewEmployeePosition = value.Position;
                NewEmployeeHireDate = value.HireDate.ToDateTime(TimeOnly.MinValue);
                NewEmployeeIsActive = value.IsActive;
            }
        }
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
    public AsyncRelayCommand ApplyReservationSortCommand { get; }
    public AsyncRelayCommand ApplyRoomSortCommand { get; }
    public AsyncRelayCommand NextReservationPageCommand { get; }
    public AsyncRelayCommand PreviousReservationPageCommand { get; }
    public AsyncRelayCommand NextRoomPageCommand { get; }
    public AsyncRelayCommand PreviousRoomPageCommand { get; }
    public ParameterRelayCommand CrudCommand { get; }
    public ParameterRelayCommand NewFormCommand { get; }
    public ParameterRelayCommand MakeCoverCommand { get; }

    public bool IsRoomSelected => SelectedRoom is not null;
    public bool IsRoomTypeSelected => SelectedRoomType is not null;
    public bool IsCustomerSelected => SelectedCustomer is not null;
    public bool IsEmployeeSelected => SelectedEmployee is not null;

    public string RoomFormTitle => SelectedRoom is null ? "New room" : $"Editing room {SelectedRoom.Number}";
    public string RoomTypeFormTitle => SelectedRoomType is null ? "New room type" : $"Editing {SelectedRoomType.Name}";
    public string CustomerFormTitle => SelectedCustomer is null ? "New customer" : $"Editing {SelectedCustomer.FirstName} {SelectedCustomer.LastName}";
    public string EmployeeFormTitle => SelectedEmployee is null ? "New employee" : $"Editing {SelectedEmployee.FirstName} {SelectedEmployee.LastName}";

    public bool IsReceptionist => !IsAdmin;

    public void StartNewForm(string? form)
    {
        var all = string.IsNullOrEmpty(form) || form == "all";
        if (all || form == "room")
        {
            SelectedRoom = null;
            ClearRoomForm();
        }
        if (all || form == "roomtype")
        {
            SelectedRoomType = null;
            ClearRoomTypeForm();
        }
        if (all || form == "customer")
        {
            SelectedCustomer = null;
            ClearCustomerForm();
        }
        if ((all && IsAdmin) || form == "employee")
        {
            SelectedEmployee = null;
            ClearEmployeeForm();
        }
        StatusMessage = "Form cleared - ready for a new entry.";
    }

    private void ClearRoomForm()
    {
        NewRoomNumber = string.Empty;
        NewRoomFloor = 0;
        NewRoomStatus = RoomStatus.Available;
        if (RoomTypes.Count > 0)
            NewRoomTypeId = RoomTypes[0].Id;
    }

    private void ReportError(Exception ex) => StatusMessage = $"Error: {ex.Message}";

    private async Task GoToReservationPage(int page)
    {
        if (page < 1 || page > ReservationTotalPages)
            return;

        ReservationPage = page;
        await InitializeAsync();
    }

    private async Task GoToRoomPage(int page)
    {
        if (page < 1 || page > RoomTotalPages)
            return;

        RoomPage = page;
        await InitializeAsync();
    }

    private async Task ApplyReservationSortAsync()
    {
        ReservationPage = 1;
        await InitializeAsync();
    }

    private async Task ApplyRoomSortAsync()
    {
        RoomPage = 1;
        await InitializeAsync();
    }

    public async Task InitializeAsync()
    {
        var selectedReservationId = SelectedReservation?.Id;
        var selectedCustomerId = SelectedCustomer?.Id;
        var selectedEmployeeId = SelectedEmployee?.Id;
        var selectedRoomId = SelectedRoom?.Id;
        var selectedRoomTypeId = SelectedRoomType?.Id;

        if (ReservationPage > ReservationTotalPages)
            ReservationPage = ReservationTotalPages;
        if (RoomPage > RoomTotalPages)
            RoomPage = RoomTotalPages;

        IsBusy = true;
        StatusMessage = "Loading data...";

        try
        {
            Stats = await Api.GetAsync<DashboardStatsDto>("api/dashboard");
            OnPropertyChanged(nameof(OccupancyRate));
            OnPropertyChanged(nameof(AvailabilityRate));
            OnPropertyChanged(nameof(PendingRate));
            OnPropertyChanged(nameof(OtherRooms));
            OnPropertyChanged(nameof(OccupancyText));

            var reservationSort = Uri.EscapeDataString(ReservationSort ?? "created");
            var reservations = await Api.GetAsync<PagedResult<ReservationDto>>(
                $"api/reservations?page={ReservationPage}&pageSize=20&sortBy={reservationSort}&sortDescending={ReservationSortDescending.ToString().ToLowerInvariant()}");
            Reservations.Clear();
            if (reservations is not null)
                foreach (var reservation in reservations.Items)
                    Reservations.Add(reservation);

            var roomSort = Uri.EscapeDataString(RoomSort ?? "number");
            var rooms = await Api.GetAsync<PagedResult<RoomDto>>(
                $"api/rooms?page={RoomPage}&pageSize=20&sortBy={roomSort}&sortDescending={RoomSortDescending.ToString().ToLowerInvariant()}");
            Rooms.Clear();
            if (rooms is not null)
                foreach (var room in rooms.Items)
                    Rooms.Add(room);

            var roomTypes = await Api.GetAsync<List<RoomTypeDto>>("api/room-types");
            RoomTypes.Clear();
            if (roomTypes is not null)
                foreach (var roomType in roomTypes)
                    RoomTypes.Add(roomType);
            if (NewRoomTypeId == Guid.Empty && RoomTypes.Count > 0)
                NewRoomTypeId = RoomTypes[0].Id;

            var customers = await Api.GetAsync<PagedResult<CustomerDto>>("api/customers?page=1&pageSize=100");
            Customers.Clear();
            if (customers is not null)
                foreach (var customer in customers.Items)
                    Customers.Add(customer);

            Employees.Clear();
            Alerts.Clear();
            if (IsAdmin)
            {
                var employees = await Api.GetAsync<PagedResult<EmployeeDto>>("api/employees?page=1&pageSize=100");
                if (employees is not null)
                    foreach (var employee in employees.Items)
                        Employees.Add(employee);
            }

            var alerts = await Api.GetAsync<List<AlertDto>>("api/alerts");
            if (alerts is not null)
                foreach (var alert in alerts)
                    Alerts.Add(alert);

            UpdateBento();

            ReservationTotalPages = Math.Max(1, reservations?.TotalPages ?? 1);
            RoomTotalPages = Math.Max(1, rooms?.TotalPages ?? 1);

            _suppressFormPopulation = true;
            SelectedReservation = selectedReservationId.HasValue
                ? Reservations.FirstOrDefault(item => item.Id == selectedReservationId.Value) : null;
            SelectedCustomer = selectedCustomerId.HasValue
                ? Customers.FirstOrDefault(item => item.Id == selectedCustomerId.Value) : null;
            SelectedEmployee = selectedEmployeeId.HasValue
                ? Employees.FirstOrDefault(item => item.Id == selectedEmployeeId.Value) : null;
            SelectedRoom = selectedRoomId.HasValue
                ? Rooms.FirstOrDefault(item => item.Id == selectedRoomId.Value) : null;
            SelectedRoomType = selectedRoomTypeId.HasValue
                ? RoomTypes.FirstOrDefault(item => item.Id == selectedRoomTypeId.Value) : null;
            _suppressFormPopulation = false;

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

    private async Task CrudAsync(object? parameter)
    {
        var action = parameter?.ToString();
        IsBusy = true;
        try
        {
            switch (action)
            {
                case "customer-create":
                    await Api.PostAsync<CustomerDto>("api/customers", new
                    {
                        FirstName = NewCustomerFirstName,
                        LastName = NewCustomerLastName,
                        Email = NewCustomerEmail,
                        Phone = NewCustomerPhone
                    });
                    StatusMessage = "Customer created.";
                    ClearCustomerForm();
                    break;

                case "customer-update" when SelectedCustomer is not null:
                    await Api.PutAsync<CustomerDto>($"api/customers/{SelectedCustomer.Id}", new
                    {
                        FirstName = NewCustomerFirstName,
                        LastName = NewCustomerLastName,
                        Email = NewCustomerEmail,
                        Phone = NewCustomerPhone
                    });
                    StatusMessage = "Customer updated.";
                    break;

                case "customer-delete" when SelectedCustomer is not null:
                    await Api.DeleteAsync($"api/customers/{SelectedCustomer.Id}");
                    StatusMessage = "Customer deleted.";
                    SelectedCustomer = null;
                    ClearCustomerForm();
                    break;

                case "employee-create":
                    await Api.PostAsync<EmployeeDto>("api/employees", NewEmployeeBody());
                    StatusMessage = "Employee created.";
                    ClearEmployeeForm();
                    break;

                case "employee-update" when SelectedEmployee is not null:
                    await Api.PutAsync<EmployeeDto>($"api/employees/{SelectedEmployee.Id}", NewEmployeeBody());
                    StatusMessage = "Employee updated.";
                    break;

                case "employee-delete" when SelectedEmployee is not null:
                    await Api.DeleteAsync($"api/employees/{SelectedEmployee.Id}");
                    StatusMessage = "Employee deleted.";
                    SelectedEmployee = null;
                    ClearEmployeeForm();
                    break;

                case "room-create":
                    await Api.PostAsync<RoomDto>("api/rooms", NewRoomBody());
                    StatusMessage = "Room created.";
                    NewRoomNumber = string.Empty;
                    break;

                case "room-update" when SelectedRoom is not null:
                    await Api.PutAsync<RoomDto>($"api/rooms/{SelectedRoom.Id}", NewRoomBody());
                    StatusMessage = "Room updated.";
                    break;

                case "room-delete" when SelectedRoom is not null:
                    await Api.DeleteAsync($"api/rooms/{SelectedRoom.Id}");
                    StatusMessage = "Room deleted.";
                    SelectedRoom = null;
                    ClearRoomForm();
                    break;

                case "roomtype-create":
                    await UploadLocalPhotoPathsAsync();
                    await Api.PostAsync<RoomTypeDto>("api/room-types", NewRoomTypeBody());
                    StatusMessage = "Room type created.";
                    ClearRoomTypeForm();
                    break;

                case "roomtype-update" when SelectedRoomType is not null:
                    await UploadLocalPhotoPathsAsync();
                    await Api.PutAsync<RoomTypeDto>($"api/room-types/{SelectedRoomType.Id}", NewRoomTypeBody());
                    StatusMessage = "Room type updated.";
                    break;

                case "roomtype-delete" when SelectedRoomType is not null:
                    await Api.DeleteAsync($"api/room-types/{SelectedRoomType.Id}");
                    StatusMessage = "Room type deleted.";
                    SelectedRoomType = null;
                    ClearRoomTypeForm();
                    break;

                case "user-create":
                    await Api.PostNoResultAsync("api/users", new
                    {
                        Email = NewUserEmail,
                        Password = NewUserPassword,
                        FirstName = NewUserFirstName,
                        LastName = NewUserLastName,
                        Role = NewUserRole,
                        Phone = NewUserPhone
                    });
                    StatusMessage = "User created.";
                    NewUserEmail = string.Empty;
                    NewUserPassword = string.Empty;
                    NewUserFirstName = string.Empty;
                    NewUserLastName = string.Empty;
                    NewUserPhone = string.Empty;
                    break;

                case "payment":
                    OpenPayment?.Invoke();
                    break;

                default:
                    StatusMessage = "Select a record first.";
                    break;
            }

            if (action != "payment")
                await InitializeAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Operation failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private object NewEmployeeBody() => new
    {
        FirstName = NewEmployeeFirstName,
        LastName = NewEmployeeLastName,
        Email = NewEmployeeEmail,
        Position = NewEmployeePosition,
        HireDate = DateOnly.FromDateTime(NewEmployeeHireDate ?? DateTime.Today),
        IsActive = NewEmployeeIsActive
    };

    private object NewRoomBody() => new
    {
        Number = NewRoomNumber,
        Floor = NewRoomFloor,
        RoomTypeId = NewRoomTypeId,
        Status = NewRoomStatus
    };

    private object NewRoomTypeBody()
    {
        var images = SplitImageEntries(NewRoomTypeImageUrls)
            .Select((url, index) => new { Url = url, IsCover = index == 0, SortOrder = index })
            .ToList();

        return new
        {
            Name = NewRoomTypeName,
            Description = NewRoomTypeDescription,
            BasePrice = NewRoomTypePrice,
            Capacity = NewRoomTypeCapacity,
            IsActive = true,
            Images = images
        };
    }

    private void ClearCustomerForm()
    {
        NewCustomerFirstName = string.Empty;
        NewCustomerLastName = string.Empty;
        NewCustomerEmail = string.Empty;
        NewCustomerPhone = string.Empty;
    }

    private void ClearEmployeeForm()
    {
        NewEmployeeFirstName = string.Empty;
        NewEmployeeLastName = string.Empty;
        NewEmployeeEmail = string.Empty;
        NewEmployeePosition = string.Empty;
        NewEmployeeHireDate = DateTime.Today;
        NewEmployeeIsActive = true;
    }

    private void ClearRoomTypeForm()
    {
        NewRoomTypeName = string.Empty;
        NewRoomTypeDescription = string.Empty;
        NewRoomTypePrice = 0;
        NewRoomTypeCapacity = 1;
        NewRoomTypeImageUrls = string.Empty;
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

    private Task ExportReservationsAsync() => ExportToDownloadsAsync("reservations", "excel");

    private Task ExportCustomersAsync() => ExportToDownloadsAsync("customers", "excel");

    private async Task ExportToDownloadsAsync(string kind, string format)
    {
        var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        Directory.CreateDirectory(downloads);
        var extension = format == "csv" ? "csv" : "xlsx";
        await ExportAsync(kind, format, Path.Combine(downloads, $"{kind}-export-{DateTime.Now:yyyyMMdd-HHmmss}.{extension}"));
    }

    public async Task ExportAsync(string kind, string format, string filePath)
    {
        try
        {
            IsBusy = true;
            var bytes = await Api.GetBytesAsync($"api/exports/{kind}?format={format}");
            await File.WriteAllBytesAsync(filePath, bytes);
            StatusMessage = $"Export saved to: {filePath}";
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

    public async Task<string> ImportCustomersAsync(string filePath)
    {
        try
        {
            IsBusy = true;
            StatusMessage = $"Importing {Path.GetFileName(filePath)}...";
            var result = await Api.PostFileAsync<ImportResult>("api/exports/customers/import", filePath);
            if (result is null)
                return "The server did not return a result.";

            await InitializeAsync();
            var message = $"Imported {result.Imported} of {result.Total} customer(s).";
            if (result.Failed > 0)
                message += $" {result.Failed} row(s) were skipped (duplicate email or missing name/email).";
            StatusMessage = message;
            return message;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Import failed: {ex.Message}";
            return StatusMessage;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private record ImportResult(int Imported, int Failed, int Total);
}
