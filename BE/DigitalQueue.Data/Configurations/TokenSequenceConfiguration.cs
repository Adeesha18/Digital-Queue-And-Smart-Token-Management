using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class TokenSequenceConfiguration : IEntityTypeConfiguration<TokenSequence>
{
    public void Configure(EntityTypeBuilder<TokenSequence> b)
    {
        b.HasKey(x => new { x.ServiceId, x.BookingDate });
        b.ToTable(DatabaseSchema.TokenSequence, t =>
        {
            t.HasCheckConstraint(DatabaseSchema.TokenSequenceConstraint, DatabaseSchema.TokenSequenceRule);
        });
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);

    }
}
