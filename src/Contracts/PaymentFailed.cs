namespace BillingSystem.Contracts;

public record PaymentFailed(
    Guid OrderId,
    string Reason,
    DateTimeOffset FailedAt);
