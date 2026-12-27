using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.HasKey(x => x.ServiceId);
        b.ToTable("Services", t =>
        {
            t.HasCheckConstraint("CK_Service_Limit", "DailyTokenLimit > 0");
            t.HasCheckConstraint("CK_Service_Duration", "EstimatedDurationMinutes > 0");
        });
        b.Property(x => x.Name).HasMaxLength(150);
        b.Property(x => x.Code).HasMaxLength(32).IsUnicode(false);
        b.HasOne(s => s.Organization).WithMany().HasForeignKey(x => x.ServiceProviderId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ServiceProviderId, x.Code }).IsUnique();

    }
}
