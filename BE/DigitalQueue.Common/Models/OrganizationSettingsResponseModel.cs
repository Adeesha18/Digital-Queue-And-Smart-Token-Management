namespace DigitalQueue.Common.Models;

public record OrganizationSettingsResponse(
    OrganizationSettings Settings,
    IReadOnlyList<string> TimeZones);
