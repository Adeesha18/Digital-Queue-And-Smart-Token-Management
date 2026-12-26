using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace DigitalQueue.Configuration;

public sealed class LoginThrottling(int windowSeconds) : IDisposable
{
    public const string Policy = "login";
    public const string RejectionTitle = "Too many login attempts. Try again later.";
    private readonly PartitionedRateLimiter<(string Address, string Email)> accounts =
        PartitionedRateLimiter.Create<(string Address, string Email), int>(key =>
            Window(HashCode.Combine(key.Address, key.Email), 5, windowSeconds));

    internal static void Add(IServiceCollection services, IConfiguration configuration)
    {
        var seconds = configuration.GetValue("LoginRateLimit:WindowSeconds", 60);
        if (seconds is < 1 or > 3600)
            throw new InvalidOperationException("LoginRateLimit:WindowSeconds must be between 1 and 3600.");

        services.AddSingleton(_ => new LoginThrottling(seconds));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                SetRetryAfter(context.HttpContext, context.Lease);
                return new(Results.Problem(statusCode: 429, title: RejectionTitle).ExecuteAsync(context.HttpContext));
            };
            options.AddPolicy(Policy, context => Window(Address(context).GetHashCode(), 30, seconds));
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
        RateLimitPartition.GetFixedWindowLimiter(hash & 4095, _ => new()
        {
            Window = TimeSpan.FromSeconds(seconds),
            PermitLimit = permits,
            QueueLimit = 0
        });

    public void Dispose() => accounts.Dispose();
}
