using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class QueueHistoryConfiguration : IEntityTypeConfiguration<QueueHistory>
{
    public void Configure(EntityTypeBuilder<QueueHistory> b)
    {
        b.HasKey(x => x.HistoryId);
        b.ToTable(DatabaseSchema.QueueHistory, t =>
        {
            t.HasCheckConstraint(DatabaseSchema.QueueHistoryActorConstraint, DatabaseSchema.QueueHistoryActorRule);
            t.HasCheckConstraint(DatabaseSchema.QueueHistoryStatesConstraint, DatabaseSchema.QueueHistoryStatesRule);
            t.HasCheckConstraint(DatabaseSchema.QueueHistorySkipConstraint, DatabaseSchema.QueueHistorySkipRule);
        });
        b.Property(x => x.OldStatus).HasConversion<string>().HasMaxLength(Limits.EnumLength).IsUnicode(false);
        b.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(Limits.EnumLength).IsUnicode(false);
        b.Property(x => x.ActorType).HasMaxLength(Limits.ActorTypeLength).IsUnicode(false);
        b.Property(x => x.Reason).HasMaxLength(Limits.ReasonLength);
        b.HasOne(x => x.Token).WithMany(x => x.History).HasForeignKey(x => x.TokenId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ChangedBy).WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Counter).WithMany().HasForeignKey(x => x.CounterId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TokenId, x.ChangedAtUtc, x.HistoryId });
    }
}
