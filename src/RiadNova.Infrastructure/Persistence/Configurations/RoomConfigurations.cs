using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RiadNova.Domain.Entities;

namespace RiadNova.Infrastructure.Persistence.Configurations;

public class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.Property(type => type.Name).HasMaxLength(100).IsRequired();
        builder.Property(type => type.Description).HasMaxLength(1000);
        builder.Property(type => type.BasePrice).HasPrecision(10, 2);

        builder.HasIndex(type => type.Name).IsUnique();
    }
}

public class RoomImageConfiguration : IEntityTypeConfiguration<RoomImage>
{
    public void Configure(EntityTypeBuilder<RoomImage> builder)
    {
        builder.Property(image => image.Url).HasMaxLength(500).IsRequired();

        builder.HasOne(image => image.RoomType)
            .WithMany(type => type.Images)
            .HasForeignKey(image => image.RoomTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.Property(room => room.Number).HasMaxLength(20).IsRequired();

        builder.HasIndex(room => room.Number).IsUnique();

        builder.HasOne(room => room.RoomType)
            .WithMany(type => type.Rooms)
            .HasForeignKey(room => room.RoomTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
