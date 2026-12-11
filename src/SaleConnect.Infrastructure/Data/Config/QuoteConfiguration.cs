using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaleConnect.Core.Entities;

namespace SaleConnect.Infrastructure.Data.Config;

public class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> b)
    {
        b.Property(x => x.QuoteNumber).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.QuoteNumber).IsUnique();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.DiscountPercent).HasPrecision(5, 2);
        b.Property(x => x.VatPercent).HasPrecision(5, 2);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.CreatedByUserId).HasMaxLength(450);

        // Xoá cơ hội thì xoá luôn báo giá của nó.
        b.HasOne(x => x.Deal).WithMany().HasForeignKey(x => x.DealId).OnDelete(DeleteBehavior.Cascade);
        // Quote -> Customer để NoAction: tránh 2 đường cascade (Customer -> Deal -> Quote và Customer -> Quote).
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.NoAction);

        b.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.QuoteId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Các cột tiền (SubTotal, Total...) là thuộc tính tính toán, không lưu xuống CSDL
        b.Ignore(x => x.SubTotal);
        b.Ignore(x => x.DiscountAmount);
        b.Ignore(x => x.AmountBeforeVat);
        b.Ignore(x => x.VatAmount);
        b.Ignore(x => x.Total);
        b.Ignore(x => x.IsEditable);
        b.Ignore(x => x.IsExpired);
    }
}

public class QuoteItemConfiguration : IEntityTypeConfiguration<QuoteItem>
{
    public void Configure(EntityTypeBuilder<QuoteItem> b)
    {
        b.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Unit).HasMaxLength(50).IsRequired();
        b.Property(x => x.UnitPrice).HasPrecision(18, 0);
        b.Property(x => x.Quantity).HasPrecision(18, 2);
        b.Ignore(x => x.LineTotal);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
