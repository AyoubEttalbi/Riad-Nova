using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RiadNova.Domain.Entities;

namespace RiadNova.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(payment => payment.Amount).HasPrecision(10, 2);
        builder.Property(payment => payment.TransactionReference).HasMaxLength(100);

        builder.HasOne(payment => payment.Reservation)
            .WithOne(reservation => reservation.Payment)
            .HasForeignKey<Payment>(payment => payment.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(payment => payment.ReservationId).IsUnique();
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(notification => notification.RecipientEmail).HasMaxLength(200).IsRequired();
        builder.Property(notification => notification.Title).HasMaxLength(200).IsRequired();
        builder.Property(notification => notification.Message).HasMaxLength(2000).IsRequired();

        builder.HasIndex(notification => notification.IsRead);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(log => log.Action).HasMaxLength(100).IsRequired();
        builder.Property(log => log.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(log => log.EntityId).HasMaxLength(100);
        builder.Property(log => log.Details).HasMaxLength(2000);
        builder.Property(log => log.UserId).HasMaxLength(450);

        builder.HasIndex(log => log.CreatedAt);
    }
}
