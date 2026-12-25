using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class ServiceScheduleConfiguration : IEntityTypeConfiguration<ServiceSchedule>
{
    public void Configure(EntityTypeBuilder<ServiceSchedule> b)
    {
        b.HasKey(x => x.ScheduleId);
        b.ToTable("ServiceSchedule", t =>
        {
            t.HasCheckConstraint("CK_ServiceSchedule_Day", "DayOfWeek <= 6");
        });
        b.HasOne(x => x.Service).WithMany(x => x.Schedule).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ServiceId, x.DayOfWeek }).IsUnique();
    }
}
