using E_Commerce.Domain.Identity;
using E_Commerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Data.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        // Stored as text ("Pending", "PaymentReceived"): readable in the database, and adding a status later is safe.
        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(o => o.DeliveryMethodName)
            .HasMaxLength(DeliveryMethod.MaxShortNameLength);

        builder.Property(o => o.DeliveryCost)
            .HasPrecision(18, 2);

        builder.Property(o => o.SubTotal)
            .HasPrecision(18, 2);

        builder.Property(o => o.PaymentIntentId)
            .HasMaxLength(Order.MaxPaymentGatewayIdsLength);

        builder.Property(o => o.RefundId)
            .HasMaxLength(Order.MaxPaymentGatewayIdsLength);

        // Optimistic concurrency: the column is a SQL Server rowversion that EF Core checks on every update.
        builder.Property(o => o.RowVersion)
            .IsRowVersion();

        builder.Ignore(o => o.Total);

        // The address is a value object stored in the Orders table (ShippingAddress_FirstName, ...).
        builder.OwnsOne(o => o.ShippingAddress, address =>
        {
            address.Property(a => a.FirstName)
                .HasMaxLength(UserAddress.MaxFieldLength);

            address.Property(a => a.LastName)
                .HasMaxLength(UserAddress.MaxFieldLength);

            address.Property(a => a.Street)
                .HasMaxLength(UserAddress.MaxFieldLength);

            address.Property(a => a.City)
                .HasMaxLength(UserAddress.MaxFieldLength);

            address.Property(a => a.Country)
               .HasMaxLength(UserAddress.MaxFieldLength);
        });
        builder.Navigation(o => o.ShippingAddress).IsRequired();

        // Lines belong to the order; the list is filled through the private _items field.
        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // A delivery method that orders point to cannot be removed from the database.
        builder.HasOne<DeliveryMethod>()
            .WithMany()
            .HasForeignKey(o => o.DeliveryMethodId)
            .OnDelete(DeleteBehavior.Restrict);

        // The guard against a double checkout: one key per user. The service checks first and replays the existing
        // order; this index is the guarantee when two identical requests arrive at the same moment.
        // It is not filtered by IsDeleted: a key stays used even if its order is later soft-deleted.
        builder.HasIndex(o => new { o.UserId, o.IdempotencyKey }, "IX_Orders_UserId_IdempotencyKey")
            .IsUnique();

        // "My orders, newest first" reads this index in order.
        builder.HasIndex(o => new { o.UserId, o.CreatedAt }, "IX_Orders_UserId_CreatedAt")
            .IsDescending(false, true);

        // The payment webhook finds an order by this id; one payment belongs to one order.
        builder.HasIndex(o => o.PaymentIntentId, "IX_Orders_PaymentIntentId")
               .IsUnique()
               .HasFilter("[PaymentIntentId] IS NOT NULL");

        builder.HasIndex(o => o.RefundId, "IX_Orders_RefundId")
               .IsUnique()
               .HasFilter("[RefundId] IS NOT NULL");
    }
}
