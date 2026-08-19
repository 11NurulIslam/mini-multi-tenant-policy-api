namespace PolicyApi.Api.Models;

public class Tenant
{
    public int Id { get; set; }
    public required string Name { get; set; }

    public List<Customer> Customers { get; set; } = [];
}
