using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderManagement.Domain.Customers;

namespace OrderManagement.Infrastructure.Persistence.Configuration;

public sealed class CustomerConfiguration 
    : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.Name)
            .IsRequired()
            .HasMaxLength(200);
        
        builder.Property(customer => customer.Email)
            .IsRequired()
            .HasMaxLength(320);
    }
}
