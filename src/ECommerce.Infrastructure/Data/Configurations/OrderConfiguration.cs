using ECommerce.Domain.Entities.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Data.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.BuyerEmail).HasMaxLength(256).IsRequired();
        builder.Property(order => order.SubTotal).HasPrecision(18, 2);
        builder.Property(order => order.DeliveryMethodPrice).HasPrecision(18, 2);
        builder.Property(order => order.DeliveryMethodShortName).HasMaxLength(50).IsRequired();
        builder.Property(order => order.DeliveryMethodDescription).HasMaxLength(200).IsRequired();
        builder.Property(order => order.DeliveryTime).HasMaxLength(100).IsRequired();
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(order => order.PaymentIntentId).HasMaxLength(100);
        builder.HasIndex(order => order.PaymentIntentId).IsUnique().HasFilter("[PaymentIntentId] IS NOT NULL");
        builder.OwnsOne(order => order.ShipToAddress, address =>
        {
            address.Property(value => value.FirstName).HasMaxLength(100).IsRequired();
            address.Property(value => value.LastName).HasMaxLength(100).IsRequired();
            address.Property(value => value.Street).HasMaxLength(200).IsRequired();
            address.Property(value => value.City).HasMaxLength(100).IsRequired();
            address.Property(value => value.Country).HasMaxLength(100).IsRequired();
        });
        builder.HasOne(order => order.DeliveryMethod).WithMany().HasForeignKey(order => order.DeliveryMethodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(order => order.Items).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(order => new { order.BuyerEmail, order.OrderDate });
    }
}
