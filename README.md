# Payment Gateway

An ASP.NET Core (.NET 8) API that lets a merchant process a card payment through an acquiring bank and retrieve it later. The bank is the Mountebank simulator in `imposters/`.

## Run and test

```bash
docker compose up -d --build                         # gateway on http://localhost:5080 (Swagger UI at /swagger), simulator on :8080
dotnet test --filter "Category!=E2E"                 # unit + integration tests, no Docker needed
docker compose up -d bank_simulator && dotnet test   # adds end-to-end tests against the simulator
```

To run the gateway outside Docker: `docker compose up -d bank_simulator`, then `dotnet run --project src/PaymentGateway.Api` (http://localhost:5067). The bank address and timeout are under `AcquiringBank` in `appsettings.json`.

## API

`POST /api/payments` with `{ "cardNumber", "expiryMonth", "expiryYear", "currency", "amount", "cvv" }`:

| Outcome | Response |
|---|---|
| Authorized or Declined by the bank | `201` with the payment: `id`, `status`, `cardNumberLastFour`, expiry, `currency`, `amount` |
| Rejected: invalid or malformed request, bank not called | `422` `{ "status": "Rejected", "errors": [...] }` |
| Unknown: no usable answer from the bank | `502` `{ "id", "status": "Unknown" }` |

`GET /api/payments/{id}` returns `200` with the payment, `503` `{ "id", "status" }` if it is still Pending or Unknown, or `404` `{ "id", "status": "NotFound" }`.

## Key decisions

```mermaid
stateDiagram-v2
    [*] --> Pending: stored before calling the bank
    Pending --> Authorized
    Pending --> Declined
    Pending --> Unknown: bank error / timeout
    Unknown --> Authorized: reconciliation (future work)
    Unknown --> Declined: reconciliation (future work)
```

- **Pending is stored before the bank is called.** A payment the bank may have authorized always leaves a record, and once Pending is stored, a client disconnect can't abandon the bank call.
- **A failed bank call makes the payment Unknown, never Declined.** After an error, timeout or unreadable response, the shopper may already have been charged. There are no automatic retries: the simulator accepts no idempotency key, so a retry could charge twice.
- **Payment states are types.** Each state is an immutable record with transitions only to its legal next states. Repository updates are compare-and-swap.
- **Card data stays out of storage and logs.** Only the last four digits are stored. `CardNumber`, `Cvv` and the request contract keep the full values out of `ToString()`.
- **One project, layered by folder** (`Http`, `Application`, `Domain`, `Infrastructure`). `Domain` depends on no other layer. The validator reuses the domain types' parsing (`CardNumber.TryParse`, …), so the two can't drift apart.

## Contract notes and assumptions

- The spec allows only `Authorized` and `Declined`, but a stored payment can also be Pending or Unknown. GET returns those with `503` instead of misreporting them. In production I would add the statuses to the contract and return `200`.
- `422` for Rejected and `201` without a `Location` header match Checkout.com's `POST /payments`.
- A `400` from the bank is treated as Declined: the bank refused the request without processing it.
- Amount is an integer in minor units and must be greater than zero. Currencies are GBP, USD and EUR. A card is valid through the end of its expiry month (UTC). Card numbers are 14–19 digits, with no Luhn check.
- Storage is in memory, as the spec allows.

## Observability

Logs are structured, and JSON outside Development. Each line carries a UTC timestamp, trace id and request id, and a caller's W3C `traceparent` is honoured. Every payment logs its id and each status change. `GET /health` serves probes, and .NET's built-in metrics record request and bank-call durations.

## Next steps for production

- Send our payment id to the bank as a reference, and reconcile Unknown and stale Pending payments against it.
- Add an idempotency key on `POST` so merchants can retry safely, then add retries to bank calls.
- Handle each bank error code explicitly, to separate rejected from unknown reliably.
- Authenticate merchants, and scope payments to their owner.
- Use durable storage with optimistic concurrency.
- Export telemetry with OpenTelemetry, count payments by outcome, and alert on the Unknown rate and bank latency.
