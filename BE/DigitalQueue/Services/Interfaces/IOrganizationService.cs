namespace DigitalQueue.Services.Interfaces;

public interface IOrganizationService
{
    OrganizationInfo PublicInfo();
    OrganizationSettingsResponse Settings();
    Task<OrganizationSettings> Update(
        OrganizationSettings input,
        CancellationToken cancellationToken);
}
