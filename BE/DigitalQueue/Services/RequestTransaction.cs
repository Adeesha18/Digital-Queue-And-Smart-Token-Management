using DigitalQueue.Data;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
namespace DigitalQueue.Services;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class SkipRequestTransactionAttribute : Attribute;

// Commit before MVC writes a success response. Disposing an incomplete transaction rolls it back.
public sealed class RequestTransaction(DigitalQueueDbContext db, IUserRepository users, RequestScope scope, QueueNotifications notifications) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (context.ActionDescriptor.EndpointMetadata.OfType<SkipRequestTransactionAttribute>().Any())
        {
            await next();
            return;
        }

        var ct = http.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (http.User.Identity?.IsAuthenticated == true)
        {
            var user = await users.Find(scope.Id, ct);
            Require(user is { IsActive: true } && http.User.IsInRole(user.Role.ToString()), Messages.AccountUnavailable, StatusCodes.Status401Unauthorized);
        }
        var org = await db.ServiceProviders
            .OrderBy(p => p.ServiceProviderId)
            .FirstOrDefaultAsync(ct)
            ?? throw new RequestFailure(StatusCodes.Status503ServiceUnavailable, Messages.OrganizationMissing);
        await db.Entry(org).Collection(p => p.WorkingDays).LoadAsync(ct);
        await db.Entry(org).Collection(p => p.Holidays).LoadAsync(ct);
        scope.Initialize(org);
        db.SavingChanges += notifications.Capture;
        var result = await next();
        if (result.Exception != null || result.Canceled ||
            result.Result is Microsoft.AspNetCore.Mvc.Infrastructure.IStatusCodeActionResult { StatusCode: >= StatusCodes.Status400BadRequest }) return;
        await transaction.CommitAsync(ct);
        await notifications.Publish(db, scope.Today);
    }
}
