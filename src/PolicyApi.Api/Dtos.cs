namespace PolicyApi.Api;

public record PolicyResponse(
    int PolicyId,
    string PolicyNumber,
    DateTime ExpirationDate,
    decimal PremiumAmount,
    int CustomerId,
    string CustomerName);

public record PolicyExpirationResponse(
    int PolicyId,
    string PolicyNumber,
    DateTime ExpirationDate);
