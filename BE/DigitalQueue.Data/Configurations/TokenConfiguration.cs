using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class TokenConfiguration : IEntityTypeConfiguration<Token>
{
    public void Configure(EntityTypeBuilder<Token> b)
    {
        b.HasOne(x => x.Provider).WithMany().HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProviderId, x.BookingDate, x.AppointmentTime }).IsUnique()
            .HasFilter(DatabaseSchema.ReservedSlotFilter);
        b.HasKey(x => x.TokenId);
        b.ToTable(DatabaseSchema.Tokens, t =>
        {
            t.HasCheckConstraint(DatabaseSchema.TokenNumberConstraint, DatabaseSchema.TokenNumberRule);
            t.HasCheckConstraint(DatabaseSchema.TokenActiveConstraint, DatabaseSchema.TokenActiveRule);
            t.HasCheckConstraint(DatabaseSchema.TokenBusyConstraint, DatabaseSchema.TokenBusyRule);
            t.HasCheckConstraint(DatabaseSchema.TokenTimesConstraint, DatabaseSchema.TokenTimesRule);
        });
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(Limits.EnumLength).IsUnicode(false);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Counter).WithMany(x => x.Tokens).HasForeignKey(x => x.CounterId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ServiceId, x.BookingDate, x.TokenNumber }).IsUnique();
        b.HasIndex(x => new { x.UserId, x.ServiceId, x.BookingDate }).IsUnique().HasFilter(DatabaseSchema.ActiveBookingFilter);
        b.HasIndex(x => x.CounterId).IsUnique().HasFilter(DatabaseSchema.OccupiedCounterFilter);
        b.HasIndex(x => new { x.ServiceId, x.BookingDate, x.Status, x.TokenNumber });
        b.HasIndex(x => new { x.UserId, x.BookingDate, x.TokenNumber });
    }
}
