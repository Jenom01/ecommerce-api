using E_Commerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Data.Configurations;

internal sealed class DeliveryMethodConfiguration : IEntityTypeConfiguration<DeliveryMethod>
{
    public void Configure(EntityTypeBuilder<DeliveryMethod> builder)
    {
        builder.Property(d => d.ShortName)
            .HasMaxLength(DeliveryMethod.MaxShortNameLength);

        builder.Property(d => d.Description)
            .HasMaxLength(DeliveryMethod.MaxDescriptionLength);

        builder.Property(d => d.DeliveryTime)
            .HasMaxLength(DeliveryMethod.MaxDeliveryTimeLength);

        builder.Property(d => d.Price)
            .HasPrecision(18, 2);

        builder.HasIndex(d => d.ShortName)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}
