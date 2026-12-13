using ECommerce.Domain.Entities.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Data.Configurations;

internal sealed class DeliveryMethodConfiguration : IEntityTypeConfiguration<DeliveryMethod>
{
    public void Configure(EntityTypeBuilder<DeliveryMethod> builder)
    {
        builder.ToTable("DeliveryMethods");
        builder.HasKey(method => method.Id);
        builder.Property(method => method.ShortName).HasMaxLength(50).IsRequired();
        builder.Property(method => method.Description).HasMaxLength(200).IsRequired();
        builder.Property(method => method.DeliveryTime).HasMaxLength(100).IsRequired();
        builder.Property(method => method.Price).HasPrecision(18, 2);
        builder.HasData(
            new DeliveryMethod { Id = 1, ShortName = "Standard", Description = "Standard delivery", DeliveryTime = "5-7 business days", Price = 5m },
            new DeliveryMethod { Id = 2, ShortName = "Express", Description = "Express delivery", DeliveryTime = "1-2 business days", Price = 10m },
            new DeliveryMethod { Id = 3, ShortName = "Pickup", Description = "Store pickup", DeliveryTime = "Ready in 1 business day", Price = 0m });
    }
}
