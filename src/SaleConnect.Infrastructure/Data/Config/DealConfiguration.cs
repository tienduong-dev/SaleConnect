using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaleConnect.Core.Entities;

namespace SaleConnect.Infrastructure.Data.Config;

public class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> b)
    {
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Value).HasPrecision(18, 0); // VNĐ không có phần thập phân
        b.Property(x => x.Stage).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.LostReason).HasMaxLength(500);
        b.Property(x => x.OwnerUserId).HasMaxLength(450);
        b.HasIndex(x => x.Stage);
        b.HasIndex(x => x.OwnerUserId);
    }
}
