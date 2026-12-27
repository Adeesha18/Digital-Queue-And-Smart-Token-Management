using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.HasKey(x => x.UserId);
        b.ToTable(DatabaseSchema.Users, t =>
        {
            t.HasCheckConstraint(DatabaseSchema.UserRoleConstraint, DatabaseSchema.UserRoleRule);
        });
        b.Property(x => x.Name).HasMaxLength(Limits.NameLength);
        b.Property(x => x.Email).HasMaxLength(Limits.EmailLength);
        b.Property(x => x.PasswordHash).HasMaxLength(Limits.PasswordHashLength);
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(Limits.EnumLength).IsUnicode(false);
        b.HasIndex(x => x.Email).IsUnique();
        b.HasOne<ServiceProvider>().WithMany().HasForeignKey(x => x.ServiceProviderId).OnDelete(DeleteBehavior.Restrict);
    }
}
