namespace DigitalQueue.Models.Permissions;

public record ResourceAccess(bool CanRead, bool CanWrite, bool CanUpdate, bool CanDelete = false);

public record AccessPermissions(ResourceAccess Services, ResourceAccess Queue, ResourceAccess Bookings,
    ResourceAccess Counters, ResourceAccess Staff, ResourceAccess Reports, bool AssignedOnly);
