using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DigitalQueue.Data.Configurations;

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.HasKey(x => x.ServiceId);
        b.ToTable("Services", t =>
        {
            t.HasCheckConstraint("CK_Service_Limit", "DailyTokenLimit > 0");
        });
        b.Property(x => x.Name).HasMaxLength(150);

    }
}
