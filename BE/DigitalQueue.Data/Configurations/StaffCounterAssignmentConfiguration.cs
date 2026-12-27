using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class StaffCounterAssignmentConfiguration : IEntityTypeConfiguration<StaffCounterAssignment>
{
    public void Configure(EntityTypeBuilder<StaffCounterAssignment> b)
    {
        b.HasKey(x => new { x.StaffUserId, x.CounterId });
        b.ToTable(DatabaseSchema.StaffCounterAssignments);
        b.HasOne(x => x.Staff).WithMany().HasForeignKey(x => x.StaffUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Counter).WithMany(x => x.Assignments).HasForeignKey(x => x.CounterId).OnDelete(DeleteBehavior.Restrict);

    }
}
