using Microsoft.EntityFrameworkCore;
using PolicyApi.Api.Data;
using PolicyApi.Api.Services;
using PolicyApi.Api.Tenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=policyapi.db";
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddScoped<PolicyService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    DbSeeder.Seed(db);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// GET /api/customers/{customerId}/policy
// Tenant-scoped: a customerId belonging to another tenant returns 404,
// identical to a customerId that does not exist at all.
app.MapGet("/api/customers/{customerId:int}/policy", async (int customerId, HttpContext http, PolicyService policyService) =>
{
    var tenantId = http.RequireTenantId();
    var policy = await policyService.GetPolicyForCustomerAsync(tenantId, customerId);
    return policy is not null
        ? Results.Ok(policy)
        : Results.NotFound(new { error = "No policy found for this customer." });
})
.AddEndpointFilter<TenantEndpointFilter>()
.WithName("GetPolicyForCustomer");

// GET /api/policies/expiring?withinDays=30
// Tenant-scoped: only ever returns policies belonging to the requesting tenant.
app.MapGet("/api/policies/expiring", async (HttpContext http, PolicyService policyService, int withinDays = 30) =>
{
    if (withinDays < 0)
    {
        return Results.BadRequest(new { error = "withinDays must be zero or a positive integer." });
    }

    var tenantId = http.RequireTenantId();
    var policies = await policyService.GetExpiringPoliciesAsync(tenantId, withinDays);
    return Results.Ok(policies);
})
.AddEndpointFilter<TenantEndpointFilter>()
.WithName("GetExpiringPolicies");

// GET /api/policies/{policyId}/expiration
// Bonus: a deterministic, tenant-scoped lookup of a single stored field.
// It either returns the exact value from the database or a 404 — there is
// no generative or inferred component, so it cannot "guess" an answer.
app.MapGet("/api/policies/{policyId:int}/expiration", async (int policyId, HttpContext http, PolicyService policyService) =>
{
    var tenantId = http.RequireTenantId();
    var result = await policyService.GetPolicyExpirationAsync(tenantId, policyId);
    return result is not null
        ? Results.Ok(result)
        : Results.NotFound(new { error = "No policy found with that id." });
})
.AddEndpointFilter<TenantEndpointFilter>()
.WithName("GetPolicyExpiration");

app.Run();
