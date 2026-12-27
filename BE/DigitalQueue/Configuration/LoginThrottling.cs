using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace DigitalQueue.Configuration;

public sealed class LoginThrottling(int windowSeconds) : IDisposable
{
    private readonly PartitionedRateLimiter<(string Address, string Email)> accounts =
        PartitionedRateLimiter.Create<(string Address, string Email), int>(key =>
            Window(HashCode.Combine(key.Address, key.Email), SecurityLimits.AccountAttempts, windowSeconds));

    internal static void Add(IServiceCollection services, IConfiguration configuration)
    {
        var seconds = configuration.GetValue(ConfigKeys.LoginWindow, SecurityLimits.WindowSeconds);
        if (seconds is < 1 or > SecurityLimits.MaxWindowSeconds)
            throw new InvalidOperationException(Messages.LoginWindowInvalid);

        services.AddSingleton(_ => new LoginThrottling(seconds));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                SetRetryAfter(context.HttpContext, context.Lease);
                return new(Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: Messages.LoginThrottled).ExecuteAsync(context.HttpContext));
            };
            options.AddPolicy(Policies.Login, context => Window(Address(context).GetHashCode(), SecurityLimits.IpAttempts, seconds));
        });
    }

    public RateLimitLease Attempt(HttpContext context, string email) =>
        accounts.AttemptAcquire((Address(context), email.Trim().ToUpperInvariant()));

    public static void SetRetryAfter(HttpContext context, RateLimitLease lease)
    {
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var delay))
            context.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(delay.TotalSeconds))
                .ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Address(HttpContext context) =>
        context.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "";

    // Bound limiter state even when clients submit many distinct addresses or emails.
    private static RateLimitPartition<int> Window(int hash, int permits, int seconds) =>
        RateLimitPartition.GetFixedWindowLimiter(hash & SecurityLimits.PartitionMask, _ => new()
        {
            Window = TimeSpan.FromSeconds(seconds),
            PermitLimit = permits,
            QueueLimit = 0
        });

    public void Dispose() => accounts.Dispose();
}
