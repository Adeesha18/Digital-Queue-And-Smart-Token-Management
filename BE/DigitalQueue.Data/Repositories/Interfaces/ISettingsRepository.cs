namespace DigitalQueue.Data.Repositories.Interfaces;

public interface ISettingsRepository
{
    Task<Entities.ServiceProvider?> GetOrganization(CancellationToken ct);
    Task SaveAudit(ConfigurationChange change, CancellationToken ct);
    Task<List<AppointmentSummary>> Appointments(AppointmentFilter filter, CancellationToken ct);
    Task<List<AppointmentSummary>> ActiveBookings(DateOnly today, CancellationToken ct);
    Task<bool> PrefixInUse(PrefixFilter filter, CancellationToken ct);
    Task<List<Service>> ServicesWithSchedules(CancellationToken ct);
    Task<List<Counter>> Counters(long? serviceId, CancellationToken ct);
    void Touch(Entities.ServiceProvider entity);
    void Touch(Service entity);
    void Touch(Counter entity);
}
