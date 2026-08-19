using PolicyApi.Api.Models;

namespace PolicyApi.Api.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.Tenants.Any())
        {
            return;
        }

        var today = DateTime.UtcNow.Date;

        var acme = new Tenant { Id = 1, Name = "Acme Insurance" };
        var globex = new Tenant { Id = 2, Name = "Globex Insurance" };
        db.Tenants.AddRange(acme, globex);

        var alice = new Customer { Id = 1, TenantId = acme.Id, Name = "Alice Johnson" };
        var bob = new Customer { Id = 2, TenantId = acme.Id, Name = "Bob Smith" };
        var carol = new Customer { Id = 3, TenantId = globex.Id, Name = "Carol White" };
        var dave = new Customer { Id = 4, TenantId = globex.Id, Name = "Dave Brown" };
        db.Customers.AddRange(alice, bob, carol, dave);

        db.Policies.AddRange(
            new Policy { Id = 1, CustomerId = alice.Id, PolicyNumber = "POL-1001", ExpirationDate = today.AddDays(10), PremiumAmount = 450.00m },
            new Policy { Id = 2, CustomerId = bob.Id, PolicyNumber = "POL-1002", ExpirationDate = today.AddDays(60), PremiumAmount = 600.00m },
            new Policy { Id = 3, CustomerId = carol.Id, PolicyNumber = "POL-2001", ExpirationDate = today.AddDays(5), PremiumAmount = 300.00m },
            new Policy { Id = 4, CustomerId = dave.Id, PolicyNumber = "POL-2002", ExpirationDate = today.AddDays(90), PremiumAmount = 800.00m }
        );

        db.SaveChanges();
    }
}
