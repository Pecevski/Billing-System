using BillingSystem.Contracts;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMassTransit(x =>
{
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });
    });
});

var app = builder.Build();

// This is the entire "producer" side of event-driven architecture:
// do the thing, then publish that it happened. No knowledge of who's
// listening downstream - could be zero services or twenty.
app.MapPost("/orders", async (CreateOrderRequest request, IPublishEndpoint publisher) =>
{
    var orderId = Guid.NewGuid();
    var lines = request.Lines
        .Select(l => new OrderLine(l.ProductName, l.Quantity, l.UnitPrice))
        .ToList();
    var total = lines.Sum(l => l.Quantity * l.UnitPrice);

    var orderPlaced = new OrderPlaced(orderId, request.CustomerId, lines, total, DateTimeOffset.UtcNow);

    await publisher.Publish(orderPlaced);

    return Results.Accepted(value: new { orderId, total });
});

app.Run();

record CreateOrderRequest(Guid CustomerId, List<OrderLineRequest> Lines);
record OrderLineRequest(string ProductName, int Quantity, decimal UnitPrice);
