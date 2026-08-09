namespace BillingSystem.Contracts;

// This is the fact the order service announces once checkout succeeds.
// Notice it's past tense - it already happened, nobody can reject it.
public record OrderPlaced(
    Guid OrderId,
    Guid CustomerId,
    IReadOnlyList<OrderLine> Lines,
    decimal Total,
    DateTimeOffset PlacedAt);

public record OrderLine(string ProductName, int Quantity, decimal UnitPrice);
