using RiadNova.Application.DTOs;

namespace RiadNova.Application.Interfaces;

public interface IPdfService
{
    byte[] GenerateReservationVoucher(ReservationDto reservation);
}
