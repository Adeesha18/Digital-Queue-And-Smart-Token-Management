using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class ServiceScheduleConfiguration : IEntityTypeConfiguration<ServiceSchedule>
{
    public void Configure(EntityTypeBuilder<ServiceSchedule> b)
    {
        b.HasKey(x => x.ScheduleId);
        b.ToTable(DatabaseSchema.ServiceSchedule, t =>
        {
            t.HasCheckConstraint(DatabaseSchema.ServiceScheduleDayConstraint, DatabaseSchema.WeekdayRule);
        });
        b.HasOne(x => x.Service).WithMany(x => x.Schedule).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ServiceId, x.DayOfWeek }).IsUnique();
    }
}
