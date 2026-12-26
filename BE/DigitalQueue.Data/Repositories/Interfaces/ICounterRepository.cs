namespace DigitalQueue.Data.Repositories.Interfaces;

public interface ICounterRepository
{
    Task<Counter?> Find(long id, CancellationToken ct);
    Task Save(Counter item, CancellationToken ct);
    Task<List<Counter>> List(long? service, long? staff, CancellationToken ct);
    Task<bool> Assigned(long staff, long service, long? counter, CancellationToken ct);
    Task<List<StaffCounterAssignment>> Assignments(long? staff, CancellationToken ct);
    Task<int> ActiveCount(long? service, long[]? ids, CancellationToken ct);
    Task<bool> Busy(long[] ids, CancellationToken ct);
    Task<bool> HasUpcomingAppointments(long counterId, DateOnly fromDate, CancellationToken ct);
    Task UpdateAssignments(IEnumerable<StaffCounterAssignment> added, CancellationToken ct);
}
