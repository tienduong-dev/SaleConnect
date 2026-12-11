using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaleConnect.Core.Entities;

namespace SaleConnect.Infrastructure.Data.Config;

public class ActivityConfiguration : IEntityTypeConfiguration<Activity>
{
    public void Configure(EntityTypeBuilder<Activity> b)
    {
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Subject).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.CreatedByUserId).HasMaxLength(450);

        b.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Cascade);
        // SQL Server không cho nhiều đường cascade (Customer -> Deal -> Activity và Customer -> Activity)
        // nên quan hệ với Deal để NoAction; khi xoá Deal phải xoá hoạt động trước (xem DealsController).
        b.HasOne(x => x.Deal).WithMany().HasForeignKey(x => x.DealId).OnDelete(DeleteBehavior.NoAction);

        b.HasIndex(x => new { x.IsCompleted, x.DueDate });
    }
}
