using Microsoft.EntityFrameworkCore;
using PolicyApi.Api.Models;

namespace PolicyApi.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Policy> Policies => Set<Policy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>()
            .HasMany(t => t.Customers)
            .WithOne(c => c.Tenant)
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Customer>()
            .HasMany(c => c.Policies)
            .WithOne(p => p.Customer)
            .HasForeignKey(p => p.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Every query that touches Customer/Policy filters by TenantId in the
        // service layer (see PolicyService). Indexing TenantId keeps that
        // filter cheap even as data grows.
        modelBuilder.Entity<Customer>().HasIndex(c => c.TenantId);
        modelBuilder.Entity<Policy>().HasIndex(p => p.CustomerId);
    }
}
