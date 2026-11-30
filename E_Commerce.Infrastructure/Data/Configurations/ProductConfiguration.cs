using E_Commerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Data.Configurations
{
    internal class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.Property(p => p.Name)
                   .HasMaxLength(Product.MaxNameLength)
                   .IsUnicode(false);

            builder.Property(p => p.Description)
                   .HasMaxLength(Product.MaxDescriptionLength);

            builder.Property(p => p.PictureUrl)
                   .HasMaxLength(Product.MaxPictureUrlLength);

            builder.Property(p => p.Price).HasPrecision(18, 2);

            builder.HasOne(p => p.Brand)
                   .WithMany(pb => pb.Products)
                   .HasForeignKey(p => p.BrandId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.Type)
                   .WithMany(pt => pt.Products)
                   .HasForeignKey(p => p.TypeId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
