namespace DigitalQueue.Services.Interfaces;

public interface ICounterService
{
    Task<CounterInfo[]> Mine(CancellationToken ct);
    Task<CounterInfo[]> List(long serviceId, CancellationToken ct);
    Task<CounterInfo> Hours(long id, CounterHours input, CancellationToken ct);
    Task<CounterInfo> Create(CounterRequest request, CancellationToken ct);
    Task<CounterInfo> Update(long counterId, CounterRequest request, CancellationToken ct);
    Task<CounterInfo> Status(long counterId, StatusRequest request, CancellationToken ct);
}
