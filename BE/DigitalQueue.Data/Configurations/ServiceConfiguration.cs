using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.HasKey(x => x.ServiceId);
        b.ToTable(DatabaseSchema.Services, t =>
        {
            t.HasCheckConstraint(DatabaseSchema.ServiceLimitConstraint, DatabaseSchema.ServiceLimitRule);
            t.HasCheckConstraint(DatabaseSchema.ServiceDurationConstraint, DatabaseSchema.ServiceDurationRule);
        });
        b.Property(x => x.Name).HasMaxLength(Limits.NameLength);
        b.Property(x => x.Code).HasMaxLength(Limits.ServiceCodeLength).IsUnicode(false);
        b.HasOne(s => s.Organization).WithMany().HasForeignKey(x => x.ServiceProviderId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ServiceProviderId, x.Code }).IsUnique();

    }
}
