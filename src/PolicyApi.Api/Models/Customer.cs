namespace PolicyApi.Api.Models;

public class Customer
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public required string Name { get; set; }

    public Tenant? Tenant { get; set; }
    public List<Policy> Policies { get; set; } = [];
}
