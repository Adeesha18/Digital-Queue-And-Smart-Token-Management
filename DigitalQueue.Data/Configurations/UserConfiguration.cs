using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.HasKey(x => x.UserId);
        b.ToTable("Users", t =>
        {
            t.HasCheckConstraint("CK_User_Role", "Role IN ('Customer','Staff','Admin')");
        });
        b.Property(x => x.Name).HasMaxLength(150);
        b.Property(x => x.Email).HasMaxLength(254);
        b.Property(x => x.PasswordHash).HasMaxLength(512);
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.HasIndex(x => x.Email).IsUnique();
        b.HasOne<ServiceProvider>().WithMany().HasForeignKey(x => x.ServiceProviderId).OnDelete(DeleteBehavior.Restrict);
    }
}
