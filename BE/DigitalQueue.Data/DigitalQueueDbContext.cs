using DigitalQueue.Data.Entities;
using Microsoft.EntityFrameworkCore;
namespace DigitalQueue.Data;

public sealed class DigitalQueueDbContext(DbContextOptions<DigitalQueueDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ServiceProvider> ServiceProviders => Set<ServiceProvider>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceSchedule> ServiceSchedule => Set<ServiceSchedule>();
    public DbSet<Counter> Counters => Set<Counter>();
    public DbSet<StaffCounterAssignment> StaffCounterAssignments => Set<StaffCounterAssignment>();
    public DbSet<TokenSequence> TokenSequence => Set<TokenSequence>();
    public DbSet<Token> Tokens => Set<Token>();
    public DbSet<QueueHistory> QueueHistory => Set<QueueHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(DigitalQueueDbContext).Assembly);
}
