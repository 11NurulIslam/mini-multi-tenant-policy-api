using Microsoft.EntityFrameworkCore;
using PolicyApi.Api.Data;

namespace PolicyApi.Api.Tenancy;

/// <summary>
/// Resolves the calling tenant from the X-Tenant-Id header before an endpoint runs.
/// This is the single choke point for tenant identity: every tenant-scoped endpoint
/// must apply this filter, and no handler is trusted to read the header itself.
/// </summary>
public class TenantEndpointFilter : IEndpointFilter
{
    public const string HeaderName = "X-Tenant-Id";
    public const string ItemsKey = "TenantId";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;

        if (!httpContext.Request.Headers.TryGetValue(HeaderName, out var headerValue) ||
            !int.TryParse(headerValue, out var tenantId))
        {
            return Results.BadRequest(new { error = $"Missing or invalid '{HeaderName}' header." });
        }

        var db = httpContext.RequestServices.GetRequiredService<AppDbContext>();
        var tenantExists = await db.Tenants.AnyAsync(t => t.Id == tenantId);
        if (!tenantExists)
        {
            return Results.Unauthorized();
        }

        httpContext.Items[ItemsKey] = tenantId;

        return await next(context);
    }
}

public static class HttpContextTenantExtensions
{
    /// <summary>
    /// Retrieves the tenant id resolved by <see cref="TenantEndpointFilter"/>.
    /// Throws if called on an endpoint that did not apply the filter — that is
    /// a coding error, not a runtime condition to handle gracefully.
    /// </summary>
    public static int RequireTenantId(this HttpContext context)
    {
        return (int)context.Items[TenantEndpointFilter.ItemsKey]!;
    }
}
