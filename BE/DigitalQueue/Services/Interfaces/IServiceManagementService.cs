namespace DigitalQueue.Services.Interfaces;

public interface IServiceManagementService
{
    Task<ServiceInfo[]> List(CancellationToken ct);
    Task<ServiceInfo> Create(ServiceRequest request, CancellationToken ct);
    Task<ServiceInfo> Update(long serviceId, ServiceRequest request, CancellationToken ct);
    Task<ServiceInfo> Status(long serviceId, StatusRequest request, CancellationToken ct);
    Task<Availability> Availability(long serviceId, DateOnly date, CancellationToken ct);
}
