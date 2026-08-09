using BillingSystem.PaymentService.Consumers;
using MassTransit;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderPlacedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });

        // This wires up a queue for OrderPlacedConsumer automatically -
        // it's the "subscription" half of pub/sub.
        cfg.ConfigureEndpoints(context);
    });
});

var host = builder.Build();
host.Run();
