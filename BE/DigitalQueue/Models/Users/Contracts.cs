namespace DigitalQueue.Models.Users;

public record Account(long UserId, string Name, string Email, UserRole Role, bool IsActive, long[] CounterIds);
public record StatusRequest([Required] bool? IsActive);
public record AssignmentRequest([Required] long[] CounterIds);
