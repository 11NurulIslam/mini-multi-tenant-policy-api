using Microsoft.EntityFrameworkCore;
using PolicyApi.Api.Data;
using PolicyApi.Api.Models;
using PolicyApi.Api.Services;
using Xunit;

namespace PolicyApi.Tests;

public class PolicyServiceTests
{
    private const int TenantA = 1;
    private const int TenantB = 2;

    private static AppDbContext CreateSeededContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        var today = DateTime.UtcNow.Date;

        db.Tenants.AddRange(
            new Tenant { Id = TenantA, Name = "Tenant A" },
            new Tenant { Id = TenantB, Name = "Tenant B" });

        // Customer 1 -> Tenant A, Customer 2 -> Tenant B.
        db.Customers.AddRange(
            new Customer { Id = 1, TenantId = TenantA, Name = "Alice (Tenant A)" },
            new Customer { Id = 2, TenantId = TenantB, Name = "Carol (Tenant B)" });

        db.Policies.AddRange(
            new Policy { Id = 1, CustomerId = 1, PolicyNumber = "A-100", ExpirationDate = today.AddDays(10), PremiumAmount = 100m },
            new Policy { Id = 2, CustomerId = 1, PolicyNumber = "A-200", ExpirationDate = today.AddDays(400), PremiumAmount = 200m },
            new Policy { Id = 3, CustomerId = 2, PolicyNumber = "B-100", ExpirationDate = today.AddDays(5), PremiumAmount = 300m });

        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task GetPolicyForCustomer_ReturnsPolicy_WhenCustomerBelongsToRequestingTenant()
    {
        await using var db = CreateSeededContext();
        var service = new PolicyService(db);

        var result = await service.GetPolicyForCustomerAsync(TenantA, customerId: 1);

        Assert.NotNull(result);
        Assert.Equal("A-100", result!.PolicyNumber);
    }

    [Fact]
    public async Task GetPolicyForCustomer_ReturnsNull_WhenCustomerBelongsToAnotherTenant()
    {
        // Customer 2 is real, but it belongs to Tenant B. A request scoped to
        // Tenant A must not be able to retrieve it just by supplying its id.
        await using var db = CreateSeededContext();
        var service = new PolicyService(db);

        var result = await service.GetPolicyForCustomerAsync(TenantA, customerId: 2);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetExpiringPolicies_OnlyReturnsPoliciesForRequestingTenant_WithinWindow()
    {
        await using var db = CreateSeededContext();
        var service = new PolicyService(db);

        var result = await service.GetExpiringPoliciesAsync(TenantA, withinDays: 30);

        var policy = Assert.Single(result);
        Assert.Equal("A-100", policy.PolicyNumber);
        Assert.All(result, p => Assert.Equal(1, p.CustomerId));
    }

    [Fact]
    public async Task GetPolicyExpiration_ReturnsNull_WhenPolicyBelongsToAnotherTenant()
    {
        // Policy 3 exists and has a real expiration date, but under Tenant B.
        await using var db = CreateSeededContext();
        var service = new PolicyService(db);

        var result = await service.GetPolicyExpirationAsync(TenantA, policyId: 3);

        Assert.Null(result);
    }
}
