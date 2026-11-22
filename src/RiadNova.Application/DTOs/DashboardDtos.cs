namespace RiadNova.Application.DTOs;

public record DashboardStatsDto(
    int TotalRooms,
    int AvailableRooms,
    int OccupiedRooms,
    int TotalCustomers,
    int TotalReservations,
    int PendingReservations,
    decimal RevenueThisMonth,
    IReadOnlyList<ReservationDto> RecentReservations);
