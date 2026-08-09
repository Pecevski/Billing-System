namespace BillingSystem.Contracts;

public record PaymentReceived(
    Guid OrderId,
    Guid PaymentId,
    decimal AmountCharged,
    DateTimeOffset ReceivedAt);
