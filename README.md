# Payment Gateway

An ASP.NET Core (.NET 8) API that lets a merchant process a card payment through an acquiring bank and retrieve it later. The bank is the Mountebank simulator in `imposters/`.

## Running

Prerequisites: Docker, plus the .NET 8 SDK to run it outside Docker or to run the tests.

**Everything in Docker**

```bash
docker compose up -d --build   # gateway on http://localhost:5080 (Swagger UI at /swagger), simulator on :8080
```

The image (`Dockerfile`) is a multi-stage build that runs as the base image's non-root `app` user. Compose runs it in the `Development` environment so Swagger UI is available, with JSON logs as in production.

**Gateway on the host**

```bash
docker compose up -d bank_simulator           # simulator only, on http://localhost:8080
dotnet run --project src/PaymentGateway.Api   # gateway on http://localhost:5067, Swagger UI at /swagger
```

The app serves plain HTTP: in production, TLS ends at the proxy or sidecar in front of it.

**Configuration**: the bank address and timeout are under `AcquiringBank` in `appsettings.json` (`BaseAddress`, `Timeout`, default 10 seconds). Override them with environment variables such as `AcquiringBank__BaseAddress`, as `docker-compose.yml` does.

## Testing

```bash
dotnet test --filter "Category!=E2E"                 # unit + integration tests, no Docker needed
docker compose up -d bank_simulator && dotnet test   # everything, including end-to-end tests against the simulator
```

- **Unit tests** cover the domain types, validator, mappings, payment processor, bank client (with a stub `HttpMessageHandler`) and repository.
- **Integration tests** run the whole app in memory (`WebApplicationFactory`) with only the bank's HTTP handler stubbed. Request and response bodies are written as raw JSON in each test, so the HTTP contract is visible where it is tested.
- **End-to-end tests** (`Category=E2E`) run the app against the real simulator. If it isn't running, they fail immediately with instructions.

## API

### `POST /api/payments`

```json
{
  "cardNumber": "2222405343248877",
  "expiryMonth": 4,
  "expiryYear": 2027,
  "currency": "GBP",
  "amount": 100,
  "cvv": "123"
}
```

| Outcome | Status | Body |
|---|---|---|
| Authorized or Declined by the bank | `201 Created` | The payment (below) |
| Rejected: invalid or malformed request; the bank is not called | `422 Unprocessable Entity` | `{ "status": "Rejected", "errors": ["Card number must be 14-19 digits."] }` |
| Unknown: the bank gave no usable answer (error, timeout, unreadable response) | `502 Bad Gateway` | `{ "id": "…", "status": "Unknown" }` |

```json
{
  "id": "3f2c1d9e-7b1a-4c55-9a0e-2d6f8b1e4a77",
  "status": "Authorized",
  "cardNumberLastFour": "8877",
  "expiryMonth": 4,
  "expiryYear": 2027,
  "currency": "GBP",
  "amount": 100
}
```

### `GET /api/payments/{id}`

| Stored state | Status | Body |
|---|---|---|
| Authorized or Declined | `200 OK` | The payment, as above |
| Pending or Unknown | `503 Service Unavailable` | `{ "id": "…", "status": "Pending" }` (see [contract notes](#contract-notes)) |
| No such payment | `404 Not Found` | `{ "id": "…", "status": "NotFound" }` |

An id that isn't a GUID matches no endpoint, so it gets an empty `404`.

## Design

### Structure

One web project, layered by folder and namespace. Each layer owns its models, so API contracts never reach storage and storage never sees the full card number.

```
src/PaymentGateway.Api/
  Http/            controller, request/response contracts, validation, contract <-> domain mapping
  Application/     PaymentProcessor and the ports it needs (IPaymentsRepository, IAcquiringBank)
  Domain/          payment states and validated value types
  Infrastructure/  Bank/ (typed HttpClient for the simulator), Persistence/ (in-memory repository)
```

A single project keeps the solution simple. The folders keep dependencies flowing inwards: within the project, `Domain` depends on no other layer and `Application` depends only on `Domain`.

### Payment lifecycle

```mermaid
stateDiagram-v2
    [*] --> Pending: stored before calling the bank
    Pending --> Authorized
    Pending --> Declined
    Pending --> Unknown: bank error / timeout
    Unknown --> Authorized: reconciliation (future work)
    Unknown --> Declined: reconciliation (future work)
```

- Each state is its own immutable record (`PendingPayment`, `UnknownPayment`, `AuthorizedPayment`, `DeclinedPayment`). A transition returns a new record and is a method only on the states it is legal from, so `Authorize()` can't be called on a `DeclinedPayment`.
- The payment is stored as **Pending before the bank is called**. With durable storage, a crash mid-call still leaves a record of a payment the bank may have authorized.
- If the bank's answer can't be used, the payment becomes **Unknown**, never Declined: the shopper may already have been charged.
- Once Pending is stored, the bank call and final update ignore the client's cancellation. A disconnecting client can't leave a payment stuck in Pending. The HttpClient timeout still bounds the call.
- `UpdateAsync(current, next)` is a compare-and-swap. It replaces the stored state only if it is still `current`, so two concurrent updates (e.g. a future reconciliation racing a late response) can't both win.

### Card data

- The full card number and CVV exist only in the incoming request and in `CardPayment`, which is passed to the bank and never stored. Stored payments keep only the last four digits.
- `CardNumber` and `Cvv` print as `****8877` and `***`, so loggers can't leak them. The raw value is available only through an explicit `Reveal()` call, which the bank client uses.
- The incoming request's `ToString()` leaves out the card number and CVV. The bank request type is a class, not a record, because a record's generated `ToString()` would print every field.
- Logs never contain the card number or CVV. An integration test captures every log line, at every level, for each outcome and checks this. See [Observability](#observability) for what is logged.

### Validation

FluentValidation in the `Http` layer checks the request. The rules come from the domain types themselves (`CardNumber.TryParse`, `Currency.TryParse`, …), so the validator and the domain can't drift apart. Once a request passes, it is mapped to domain types: card number, CVV, expiry and currency can't hold invalid values. The amount > 0 rule lives in the validator only, as `Money` itself accepts any amount.

A body that can't be read is rejected by a filter on the POST action with the same `Rejected` body.

### Bank client

| Simulator response | Result |
|---|---|
| `200` with `authorized: true` and a code | Authorized |
| `200` with `authorized: false` | Declined |
| `400` | Declined: the bank rejected the request on the payload and did not process it  |
| Any other status, a timeout, a network error, unreadable JSON, or `authorized: true` without a code | Unknown |

There are **no automatic retries**. The simulator accepts no idempotency key or payment reference, so retrying after a timeout could charge the shopper twice.

### Observability

- **Logs** are structured. Every outcome is logged with its payment id and status: Pending (with the card's last four digits), then Authorized, Declined or Unknown (with the bank error). Rejected requests are logged with only the names of the invalid fields. A `400` from the bank is logged as a warning, because the gateway validates everything the bank checks, so it means the two have drifted apart.
- **Format**: outside Development, logs are JSON on stdout with scopes, so each line carries its request and trace id for a log pipeline to collect. Development keeps the readable console format.
- **Health**: `GET /health` returns `200 Healthy` for a load balancer or orchestrator probe.
- **Metrics**: .NET 8 already records request duration by route and status code (`http.server.request.duration`) and bank call duration by status code (`http.client.request.duration`). View them locally with `dotnet-counters monitor -n PaymentGateway.Api --counters Microsoft.AspNetCore.Hosting,System.Net.Http`.

## Assumptions

- **Amount** must be greater than zero. The spec only says "integer". It is a `long` in minor units throughout.
- **Currencies** are GBP, USD and EUR, matched case-sensitively as ISO 4217 codes (`gbp` is rejected).
- **Expiry**: a card is valid through the last day of its expiry month, so the current month is accepted. "Today" is the UTC date.
- **JSON numbers** are strict: `"amount": "100"` is rejected, not coerced.
- **Card numbers** must be 14–19 digits with no spaces or separators. There is no Luhn check, because the spec doesn't ask for one.
- **Storage** is in memory, as the spec allows, so payments are lost on restart.

## Contract notes

- **Pending and Unknown on GET.** The spec allows only `Authorized` and `Declined` as statuses, but a payment can also be Pending (mid-call) or Unknown (the bank's answer was lost). Returning either as Authorized or Declined would be wrong, so GET returns `503` with the real status until the contract can express it. In production I would add these statuses to the contract and return them with `200`.
- **Unknown on POST** returns `502 Bad Gateway`: the upstream bank failed to give a usable answer. The body includes the payment id so the merchant can check the payment later.
- **`201 Created` without a `Location` header**, the same as Checkout.com's `POST /payments`. The id is in the body.

## Production notes (not implemented)

- **Payment reference at the acquirer.** Send our payment id with the bank request. It exists before the call because Pending is stored first. It is what makes Unknown payments recoverable: we can ask the bank for the payment's status, retry safely, and match settlement files.
- **Reconciliation.** A background job that settles Unknown (and stale Pending) payments by asking the bank, using the `Unknown → Authorized | Declined` transitions and compare-and-swap updates that already exist.
- **Idempotency key and merchant reference** on `POST`, so a merchant can safely retry after a timeout without creating a second payment.
- **Retries** for bank calls, once the bank supports a reference or idempotency key.
- **Explicit handling of each bank error code**, to reliably assign rejected vs unknown.
- **Authentication and merchant scoping.** There is no authentication today, so anyone with a payment id can read it. Each payment should belong to a merchant, and GET should only return the caller's own payments.
- **Durable storage** with an optimistic-concurrency token in place of the in-memory compare-and-swap.
- **Observability**: export logs, metrics and traces with OpenTelemetry. Add a payments counter by outcome, and alert on the Unknown rate and bank latency.
