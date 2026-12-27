using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace DigitalQueue.Infrastructure.Errors;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var failure = exception as RequestFailure;
        if (exception is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException || exception.GetBaseException() is SqlException { Number: 2601 or 2627 or 1205 })
            failure = new(409, "Duplicate or concurrent update. Refresh and try again.");
        if (failure is null)
            logger.LogError("Request {Trace} failed: {ErrorType}", context.TraceIdentifier, exception.GetBaseException().GetType().Name);

        await Results.Problem(statusCode: failure?.Status ?? 500,
            title: failure?.Message ?? "Unexpected server error.",
            extensions: new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier }).ExecuteAsync(context);
        return true;
    }
}
