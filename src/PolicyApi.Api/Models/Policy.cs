namespace PolicyApi.Api.Models;

public class Policy
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public required string PolicyNumber { get; set; }
    public DateTime ExpirationDate { get; set; }
    public decimal PremiumAmount { get; set; }

    public Customer? Customer { get; set; }
}
