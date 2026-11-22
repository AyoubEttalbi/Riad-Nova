using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RiadNova.Domain.Entities;

namespace RiadNova.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.Property(customer => customer.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(customer => customer.LastName).HasMaxLength(100).IsRequired();
        builder.Property(customer => customer.Email).HasMaxLength(200).IsRequired();
        builder.Property(customer => customer.Phone).HasMaxLength(30);
        builder.Property(customer => customer.IdentityUserId).HasMaxLength(450);

        builder.HasIndex(customer => customer.Email).IsUnique();
        builder.HasIndex(customer => customer.IdentityUserId);
    }
}

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.Property(employee => employee.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(employee => employee.LastName).HasMaxLength(100).IsRequired();
        builder.Property(employee => employee.Email).HasMaxLength(200).IsRequired();
        builder.Property(employee => employee.Position).HasMaxLength(100);
        builder.Property(employee => employee.IdentityUserId).HasMaxLength(450);

        builder.HasIndex(employee => employee.Email).IsUnique();
    }
}
