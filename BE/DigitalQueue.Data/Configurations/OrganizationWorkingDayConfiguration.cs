using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalQueue.Data.Configurations;

public sealed class OrganizationWorkingDayConfiguration : IEntityTypeConfiguration<OrganizationWorkingDay>
{
    public void Configure(EntityTypeBuilder<OrganizationWorkingDay> b)
    {
        b.HasKey(x => x.OrganizationWorkingDayId);
        b.ToTable("OrganizationWorkingDays", t =>
        {
            t.HasCheckConstraint("CK_OrganizationWorkingDay_Day", "DayOfWeek <= 6");
            t.HasCheckConstraint("CK_OrganizationWorkingDay_Hours", "Opens < Closes");
        });
        b.HasIndex(x => new { x.ServiceProviderId, x.DayOfWeek }).IsUnique();
        b.HasOne(x => x.ServiceProvider).WithMany(p => p.WorkingDays)
            .HasForeignKey(x => x.ServiceProviderId).OnDelete(DeleteBehavior.Cascade);
    }
}
