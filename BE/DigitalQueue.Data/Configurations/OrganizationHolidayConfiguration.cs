using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalQueue.Data.Configurations;

public sealed class OrganizationHolidayConfiguration : IEntityTypeConfiguration<OrganizationHoliday>
{
    public void Configure(EntityTypeBuilder<OrganizationHoliday> b)
    {
        b.HasKey(x => x.OrganizationHolidayId);
        b.Property(x => x.Name).HasMaxLength(Limits.HolidayNameLength).IsRequired();
        b.HasIndex(x => new { x.ServiceProviderId, x.Date }).IsUnique();
        b.HasOne(x => x.ServiceProvider).WithMany(p => p.Holidays)
            .HasForeignKey(x => x.ServiceProviderId).OnDelete(DeleteBehavior.Cascade);
    }
}