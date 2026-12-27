using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalQueue.Data.Configurations;

public sealed class OrganizationWorkingDayConfiguration : IEntityTypeConfiguration<OrganizationWorkingDay>
{
    public void Configure(EntityTypeBuilder<OrganizationWorkingDay> b)
    {
        b.HasKey(x => x.OrganizationWorkingDayId);
        b.ToTable(DatabaseSchema.OrganizationWorkingDays, t =>
        {
            t.HasCheckConstraint(DatabaseSchema.OrganizationWeekdayConstraint, DatabaseSchema.WeekdayRule);
            t.HasCheckConstraint(DatabaseSchema.OrganizationWorkingDayHoursConstraint, DatabaseSchema.OrganizationWorkingDayHoursRule);
        });
        b.HasIndex(x => new { x.ServiceProviderId, x.DayOfWeek }).IsUnique();
        b.HasOne(x => x.ServiceProvider).WithMany(p => p.WorkingDays)
            .HasForeignKey(x => x.ServiceProviderId).OnDelete(DeleteBehavior.Cascade);
    }
}
