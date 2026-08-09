# Billing system - step 1: the first event hop

This is the smallest possible slice of the full project: one producer
(OrderService), one broker (RabbitMQ), one consumer (PaymentService).
Get this loop working end to end before we add BillingService and
NotificationService.

## What's here

- `src/Contracts` - the event contracts (`OrderPlaced`, `PaymentReceived`,
  `PaymentFailed`). Shared library so producer and consumer agree on shape.
- `src/OrderService` - a minimal Web API. `POST /orders` publishes
  `OrderPlaced` and returns immediately. It does not know or care that
  PaymentService exists.
- `src/PaymentService` - a background worker. Consumes `OrderPlaced`,
  simulates a card charge, publishes `PaymentReceived` or `PaymentFailed`.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (current LTS)
- Docker (for RabbitMQ)

## Setup

```bash
# 1. Start RabbitMQ
docker compose up -d

# 2. Create the solution and wire up the projects
dotnet new sln -n BillingSystem
dotnet sln add src/Contracts/Contracts.csproj src/OrderService/OrderService.csproj src/PaymentService/PaymentService.csproj

# 3. Restore packages
dotnet restore
```

Check RabbitMQ came up: http://localhost:15672 (login `guest` / `guest`).
You should see an empty broker with no queues yet - PaymentService creates
its queue automatically the first time it starts.

## Run it

Open two terminals:

```bash
# terminal 1
dotnet run --project src/OrderService

# terminal 2
dotnet run --project src/PaymentService
```

Watch terminal 2 - as soon as OrderService starts, MassTransit will have
already declared the queue and exchange in RabbitMQ, even before any
message arrives. That's the subscription being registered.

## Try it

OrderService will print the port it's listening on (something like
`http://localhost:5188`) - use that in place of `<port>` below.

A small order (succeeds):

```bash
curl -X POST http://localhost:<port>/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "11111111-1111-1111-1111-111111111111",
    "lines": [{ "productName": "Keyboard", "quantity": 1, "unitPrice": 75.00 }]
  }'
```

A large order (fails, on purpose - the toy rule in `OrderPlacedConsumer`
rejects anything over $1000):

```bash
curl -X POST http://localhost:<port>/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "11111111-1111-1111-1111-111111111111",
    "lines": [{ "productName": "Server rack", "quantity": 1, "unitPrice": 1500.00 }]
  }'
```

Watch PaymentService's console log both cases. Then open the RabbitMQ
management UI and look at the **Exchanges** and **Queues** tabs - you'll
see the `OrderPlaced` exchange OrderService publishes to, and the queue
PaymentService's consumer is bound to. This is worth spending a few
minutes clicking around in - it makes the abstraction concrete.

## What to notice

- OrderService has zero reference to PaymentService - no URL, no port,
  no knowledge it exists. Delete PaymentService entirely and OrderService
  still works fine; the events just go unread.
- If you stop PaymentService, place a few orders, then start it again -
  the queued `OrderPlaced` messages are waiting for it. That's the
  durability a direct HTTP call doesn't give you for free.
- Nothing here is idempotent yet. If PaymentService crashes after
  charging the card but before the `PaymentReceived` message is acked,
  RabbitMQ will redeliver `OrderPlaced` and it'll charge again. That's
  deliberate - we're adding deduplication as the next step, once you've
  seen why it's needed.

## Not built yet (comes next)

- `BillingService` - consumes `PaymentReceived`, generates the invoice
- `NotificationService` - consumes `InvoiceGenerated`, "sends" it
- Idempotency / deduplication in PaymentService
- `PaymentFailed` → order cancellation (the compensating action)
