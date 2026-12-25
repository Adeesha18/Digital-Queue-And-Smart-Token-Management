namespace DigitalQueue.Data.Repositories.Interfaces;

public interface IServiceRepository
{
    Task<Service?> Find(long id, CancellationToken ct);
    Task<List<Service>> List(bool activeOnly, long? staff, CancellationToken ct);
    Task Save(Service item, CancellationToken ct);
    Task<int> Used(long id, DateOnly date, CancellationToken ct);
    Task<Dictionary<DateOnly, int>> Demand(long id, DateOnly today, CancellationToken ct);
    Task<bool> Outstanding(long id, DateOnly today, CancellationToken ct);
}
