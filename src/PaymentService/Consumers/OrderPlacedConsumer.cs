using BillingSystem.Contracts;
using MassTransit;

namespace BillingSystem.PaymentService.Consumers;

public class OrderPlacedConsumer : IConsumer<OrderPlaced>
{
    private readonly ILogger<OrderPlacedConsumer> _logger;

    public OrderPlacedConsumer(ILogger<OrderPlacedConsumer> logger)
    {
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderPlaced> context)
    {
        var order = context.Message;

        _logger.LogInformation("Charging order {OrderId} for {Total:C}", order.OrderId, order.Total);

        // Simulate a payment gateway call (Stripe, Adyen, etc. in a real system).
        await Task.Delay(500);

        // Toy rule so you can see both the success and failure event paths.
        var success = order.Total < 1000m;

        if (success)
        {
            await context.Publish(new PaymentReceived(
                order.OrderId,
                Guid.NewGuid(),
                order.Total,
                DateTimeOffset.UtcNow));

            _logger.LogInformation("Payment succeeded for order {OrderId}", order.OrderId);
        }
        else
        {
            await context.Publish(new PaymentFailed(
                order.OrderId,
                "Amount exceeds simulated card limit",
                DateTimeOffset.UtcNow));

            _logger.LogWarning("Payment failed for order {OrderId}", order.OrderId);
        }
    }
}
