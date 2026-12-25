namespace DigitalQueue.ConsoleClient.Models;

public record Credentials(string Email, string Password);
public record Registration(string Name, string Email, string Password);
public record Session(string AccessToken, string Role);
public record Booking(long ServiceId, DateOnly BookingDate);
public record Availability(DateOnly Date, int Remaining, bool IsOpen);
public record ServiceSettings(string Name, int DailyTokenLimit, int[] OpenDays);
public record CounterSettings(string Name, long ServiceId);
public record Status(bool IsActive);
public record Assignments(long[] CounterIds);
public record ReasonRequest(string? Reason);
