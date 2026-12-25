using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class QueueHistoryConfiguration : IEntityTypeConfiguration<QueueHistory>
{
    public void Configure(EntityTypeBuilder<QueueHistory> b)
    {
        b.HasKey(x => x.HistoryId);
        b.ToTable("QueueHistory", t =>
        {
            t.HasCheckConstraint("CK_QueueHistory_Actor", "(ActorType='System' AND ChangedByUserId IS NULL) OR (ActorType='User' AND ChangedByUserId IS NOT NULL)");
            t.HasCheckConstraint("CK_QueueHistory_States", "OldStatus IN ('Booked','Waiting','Called','InService','Completed','Cancelled','Skipped') AND NewStatus IN ('Booked','Waiting','Called','InService','Completed','Cancelled','Skipped')");
            t.HasCheckConstraint("CK_QueueHistory_Skip", "NewStatus <> 'Skipped' OR (Reason IS NOT NULL AND LEN(Reason)>0)");
        });
        b.Property(x => x.OldStatus).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.ActorType).HasMaxLength(10).IsUnicode(false);
        b.Property(x => x.Reason).HasMaxLength(500);
        b.HasOne(x => x.Token).WithMany(x => x.History).HasForeignKey(x => x.TokenId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ChangedBy).WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Counter).WithMany().HasForeignKey(x => x.CounterId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TokenId, x.ChangedAtUtc, x.HistoryId });
    }
}
