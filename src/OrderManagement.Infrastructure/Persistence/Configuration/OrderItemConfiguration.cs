using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Infrastructure.Persistence.Configuration;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");

        builder.HasKey(orderItem => orderItem.Id);

        builder.Property(orderItem => orderItem.ProductId)
            .IsRequired();

        builder.Property(orderItem => orderItem.ProductName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(orderItem => orderItem.UnitPrice)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(orderItem => orderItem.Quantity)
            .IsRequired();

        builder.Ignore(orderitem => orderitem.LineTotal);
        
    }
}
