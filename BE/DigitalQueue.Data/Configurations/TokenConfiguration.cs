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
            .HasFilter("[ProviderId] IS NOT NULL AND [IsActiveBooking] = 1");
        b.HasKey(x => x.TokenId);
        b.ToTable("Tokens", t =>
        {
            t.HasCheckConstraint("CK_Token_Number", "TokenNumber > 0");
            t.HasCheckConstraint("CK_Token_Active", "(IsActiveBooking=1 AND Status IN ('Booked','Waiting','Called','InService')) OR (IsActiveBooking=0 AND Status IN ('Completed','Cancelled','Skipped'))");
            t.HasCheckConstraint("CK_Token_Busy", "(OccupiesCounter=1 AND Status IN ('Called','InService') AND CounterId IS NOT NULL) OR (OccupiesCounter=0 AND Status NOT IN ('Called','InService'))");
            t.HasCheckConstraint("CK_Token_Times", "CalledAtUtc >= IssuedAtUtc AND StartedAtUtc >= CalledAtUtc AND CompletedAtUtc >= StartedAtUtc");
        });
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Counter).WithMany(x => x.Tokens).HasForeignKey(x => x.CounterId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ServiceId, x.BookingDate, x.TokenNumber }).IsUnique();
        b.HasIndex(x => new { x.UserId, x.ServiceId, x.BookingDate }).IsUnique().HasFilter("[IsActiveBooking] = 1");
        b.HasIndex(x => x.CounterId).IsUnique().HasFilter("[OccupiesCounter] = 1");
        b.HasIndex(x => new { x.ServiceId, x.BookingDate, x.Status, x.TokenNumber });
        b.HasIndex(x => new { x.UserId, x.BookingDate, x.TokenNumber });
    }
}
