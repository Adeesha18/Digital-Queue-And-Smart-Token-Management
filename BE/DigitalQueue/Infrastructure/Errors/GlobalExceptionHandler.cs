using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace DigitalQueue.Infrastructure.Errors;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var failure = exception as RequestFailure;
        if (exception is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException || exception.GetBaseException() is SqlException { Number: DatabaseErrors.DuplicateIndex or DatabaseErrors.DuplicateKey or DatabaseErrors.Deadlock })
            failure = new(StatusCodes.Status409Conflict, Messages.ConcurrentUpdate);
        if (failure is null)
            logger.LogError(Messages.RequestLog, context.TraceIdentifier, exception.GetBaseException().GetType().Name);

        await Results.Problem(statusCode: failure?.Status ?? StatusCodes.Status500InternalServerError,
            title: failure?.Message ?? Messages.UnexpectedError,
            extensions: new Dictionary<string, object?> { [ApiMetadata.TraceId] = context.TraceIdentifier }).ExecuteAsync(context);
        return true;
    }
}
