using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalQueue.Data.Configurations;

public sealed class ServiceProviderConfiguration : IEntityTypeConfiguration<ServiceProvider>
{
    public void Configure(EntityTypeBuilder<ServiceProvider> b)
    {
        b.HasKey(x => x.ServiceProviderId);
        b.Property(x => x.Name).HasMaxLength(150);
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => x.Name).IsUnique();
        b.HasMany(x => x.Holidays).WithOne(h => h.ServiceProvider)
            .HasForeignKey(h => h.ServiceProviderId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.WorkingDays).WithOne(w => w.ServiceProvider)
            .HasForeignKey(w => w.ServiceProviderId).OnDelete(DeleteBehavior.Cascade);
    }
}
