using Microsoft.EntityFrameworkCore;
using PolicyApi.Api.Data;

namespace PolicyApi.Api.Services;

/// <summary>
/// All tenant scoping lives here, in the query itself, rather than being
/// applied by filtering results after the fact. A customerId/policyId that
/// belongs to another tenant simply never matches the WHERE clause, so it
/// is indistinguishable from "does not exist" — callers cannot use this API
/// to learn whether a record exists in another tenant.
/// </summary>
public class PolicyService(AppDbContext db)
{
    public async Task<PolicyResponse?> GetPolicyForCustomerAsync(int tenantId, int customerId)
    {
        return await db.Policies
            .Where(p => p.CustomerId == customerId && p.Customer!.TenantId == tenantId)
            .Select(p => new PolicyResponse(
                p.Id,
                p.PolicyNumber,
                p.ExpirationDate,
                p.PremiumAmount,
                p.CustomerId,
                p.Customer!.Name))
            .FirstOrDefaultAsync();
    }

    public async Task<List<PolicyResponse>> GetExpiringPoliciesAsync(int tenantId, int withinDays)
    {
        var today = DateTime.UtcNow.Date;
        var cutoff = today.AddDays(withinDays);

        return await db.Policies
            .Where(p => p.Customer!.TenantId == tenantId
                        && p.ExpirationDate >= today
                        && p.ExpirationDate <= cutoff)
            .OrderBy(p => p.ExpirationDate)
            .Select(p => new PolicyResponse(
                p.Id,
                p.PolicyNumber,
                p.ExpirationDate,
                p.PremiumAmount,
                p.CustomerId,
                p.Customer!.Name))
            .ToListAsync();
    }

    public async Task<PolicyExpirationResponse?> GetPolicyExpirationAsync(int tenantId, int policyId)
    {
        return await db.Policies
            .Where(p => p.Id == policyId && p.Customer!.TenantId == tenantId)
            .Select(p => new PolicyExpirationResponse(p.Id, p.PolicyNumber, p.ExpirationDate))
            .FirstOrDefaultAsync();
    }
}
