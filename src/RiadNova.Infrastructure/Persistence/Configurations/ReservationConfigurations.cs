using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RiadNova.Domain.Entities;

namespace RiadNova.Infrastructure.Persistence.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.Property(reservation => reservation.Reference).HasMaxLength(30).IsRequired();
        builder.Property(reservation => reservation.TotalPrice).HasPrecision(10, 2);
        builder.Property(reservation => reservation.Notes).HasMaxLength(1000);

        builder.HasIndex(reservation => reservation.Reference).IsUnique();
        builder.HasIndex(reservation => new { reservation.CheckIn, reservation.CheckOut });
        builder.HasIndex(reservation => reservation.Status);

        builder.HasOne(reservation => reservation.Customer)
            .WithMany(customer => customer.Reservations)
            .HasForeignKey(reservation => reservation.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ReservationRoomConfiguration : IEntityTypeConfiguration<ReservationRoom>
{
    public void Configure(EntityTypeBuilder<ReservationRoom> builder)
    {
        builder.HasKey(link => new { link.ReservationId, link.RoomId });
        builder.Property(link => link.PricePerNight).HasPrecision(10, 2);

        builder.HasOne(link => link.Reservation)
            .WithMany(reservation => reservation.Rooms)
            .HasForeignKey(link => link.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(link => link.Room)
            .WithMany(room => room.Reservations)
            .HasForeignKey(link => link.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(link => link.RoomId);
    }
}
