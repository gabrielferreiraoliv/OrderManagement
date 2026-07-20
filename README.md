# Order Management API

A small e-commerce order API built with .NET 10, Clean Architecture and CQRS.
It's a compact codebase, so the focus is on structure and tests rather than on
piling up features.

## Tech stack

| Concern       | Choice                                                     |
| ------------- | ---------------------------------------------------------- |
| Runtime       | .NET 10, ASP.NET Core Web API (Controllers)                |
| Architecture  | Clean Architecture (Domain / Application / Infrastructure / API) |
| App model     | CQRS with MediatR                                          |
| Persistence   | EF Core 10 + SQLite, migrations applied on startup         |
| Auth          | JWT bearer, fixed in-memory user                           |
| Validation    | FluentValidation via a MediatR pipeline behavior           |
| Logging       | Serilog + a logging behavior (request/response + timing)   |
| Tracing       | OpenTelemetry (console exporter)                           |
| Tests         | xUnit (unit + integration with WebApplicationFactory)      |
| Packaging     | Docker + docker-compose (optional SonarQube)               |

## Some decisions

**Controllers over Minimal API.** Either was allowed. I went with controllers because
the routing/auth/response-type attributes keep the HTTP layer easy to read and feed
Swagger for free. The actions stay thin: they just build a MediatR message and send it,
no business logic. For an app this size it's mostly a style call.

**Layer dependencies.**

```
API  ->  Application  ->  Domain
 \-----> Infrastructure -> Domain
Infrastructure implements the interfaces Application defines
```

Domain has no dependencies. Application depends only on Domain and defines the interfaces
(`IOrderRepository`, `IUnitOfWork`, `IJwtTokenGenerator`, `IUserAuthenticationService`).
Infrastructure and API are the outer layers.

**Business rules live in the domain.** `Order` is the aggregate root; you change its state
through `Create` and `Cancel`, which enforce the invariants, so you can't end up with an
invalid order. `TotalAmount` is computed from the items and never persisted, so it can't
drift. The "only Pending orders can be cancelled" rule sits in `Order.Cancel()`, not in a
controller or handler.

**A specific repository, not `IRepository<T>`.** Order is the only aggregate that needs
persistence, so a dedicated `IOrderRepository` with just the operations it needs is clearer
than a generic one. `IUnitOfWork` is kept separate so handlers decide when to commit (the
`DbContext` implements it).

**One error contract (RFC 7807).** `GlobalExceptionHandler` maps exceptions to ProblemDetails:

| Exception               | Status | Meaning                       |
| ----------------------- | ------ | ----------------------------- |
| `ValidationException`   | 400    | Input failed validation       |
| `UnauthorizedException` | 401    | Bad login                     |
| `NotFoundException`     | 404    | Aggregate not found           |
| `DomainException`       | 409    | Business-rule violation       |
| anything else           | 500    | Unexpected (details not leaked)|

Controllers have no try/catch.

## Endpoints

Order routes need a JWT (`Authorization: Bearer <token>`).

| Method | Route                             | Description                    |
| ------ | --------------------------------- | ------------------------------ |
| POST   | `/auth/login`                     | Returns a JWT. User: `dev@martech.com` / `Senha@123` |
| POST   | `/api/orders`                     | Create an order                |
| GET    | `/api/orders?page=1&pageSize=10`  | List orders (newest first)     |
| GET    | `/api/orders/{id}`                | Get an order                   |
| PATCH  | `/api/orders/{id}/cancel`         | Cancel a pending order         |

Rules: an order needs at least one item, quantity and unit price must be greater than zero,
only Pending orders can be cancelled, and `TotalAmount` is the sum of `UnitPrice * Quantity`.

## Running locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet run --project src/OrderManagement.Api
```

The API starts on the Kestrel dev port shown in the console. Migrations run on startup and
create `orders.db` in the working directory. Swagger is at `/swagger` in Development, and
there's a request collection in
[`src/OrderManagement.Api/OrderManagement.Api.http`](src/OrderManagement.Api/OrderManagement.Api.http).

Quick curl check:

```bash
TOKEN=$(curl -s -X POST http://localhost:8080/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"dev@martech.com","password":"Senha@123"}' | jq -r .accessToken)

curl -s -X POST http://localhost:8080/api/orders \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"customerId":"8f9b1c2d-3e4f-5a6b-7c8d-9e0f1a2b3c4d",
       "items":[{"productName":"Keyboard","quantity":2,"unitPrice":100.00}]}'

curl -s "http://localhost:8080/api/orders?page=1&pageSize=10" -H "Authorization: Bearer $TOKEN"
```

## Running with Docker

```bash
docker compose up --build
```

API on `http://localhost:8080` (Swagger at `/swagger`). The SQLite file lives in the
`order-data` volume at `/data/orders.db`. Stop with `docker compose down` (`-v` also drops
the volume).

## Tests

```bash
dotnet test
```

`OrderManagement.UnitTests` covers the domain invariants and every handler (handlers use
NSubstitute, no database). `OrderManagement.IntegrationTests` boots the real API with
`WebApplicationFactory` against a throwaway SQLite file and runs the full
create -> get -> list -> cancel lifecycle plus the 400/401/404/409 paths.

## Observability

Serilog writes structured logs to the console, and the logging behavior adds a line per
command/query with its elapsed time. `UseSerilogRequestLogging` summarizes each request.
OpenTelemetry tracing is on with a console exporter, so request spans show up in the console.

## SonarQube (optional)

There's a `sonarqube` service in `docker-compose.yml` under the `sonar` profile (it's heavy,
so it doesn't start by default):

```bash
docker compose --profile sonar up -d sonarqube   # http://localhost:9000, admin/admin
dotnet tool install --global dotnet-sonarscanner
dotnet sonarscanner begin /k:"OrderManagement" /d:sonar.host.url="http://localhost:9000" /d:sonar.token="<TOKEN>"
dotnet build
dotnet sonarscanner end /d:sonar.token="<TOKEN>"
```

## Project structure

```
src
├── OrderManagement.Domain          # entities, enums, invariants (no dependencies)
├── OrderManagement.Application      # CQRS, interfaces, behaviors (depends on Domain)
├── OrderManagement.Infrastructure   # EF Core, repository, JWT (depends on Application)
└── OrderManagement.Api              # controllers, Program, middleware
tests
├── OrderManagement.UnitTests
└── OrderManagement.IntegrationTests
```

## Notes

- The fixed user (`dev@martech.com` / `Senha@123`) is checked in memory with a constant-time
  compare, behind `IUserAuthenticationService` so a real user store can replace it later. The
  JWT secret is in `appsettings.json` for this test; in production it would come from a secret
  store or env var.
- SQLite stores `decimal` as `decimal(18,2)` to keep money off floating point.
- The SQLite provider pulls in `SQLitePCLRaw.lib.e_sqlite3` 2.1.11, which has an advisory, so
  Infrastructure pins `SQLitePCLRaw.bundle_e_sqlite3` to 2.1.12 to keep the build clean.
