namespace DigitalQueue.Services.Interfaces;

public interface IServiceQueryService
{
    BookingWindowResponse BookingWindow();
    Task<ServicePerformance[]> Performance(CancellationToken cancellationToken);
    Task<ProviderAvailability> Providers(
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken);
    Task<CapacityResponse> Capacity(
        CapacityPreview input,
        CancellationToken cancellationToken);
}
