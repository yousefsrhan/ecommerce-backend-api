using ECommerce.Domain.Entities.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Data.Configurations;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Price).HasPrecision(18, 2);
        builder.OwnsOne(item => item.Product, product =>
        {
            product.Property(value => value.ProductId).IsRequired();
            product.Property(value => value.ProductName).HasMaxLength(100).IsRequired();
            product.Property(value => value.PictureUrl).HasMaxLength(200).IsRequired();
        });
    }
}
