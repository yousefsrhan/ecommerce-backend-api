# ECommerce Backend API

An ASP.NET Core 8 ecommerce backend covering the catalog, authenticated baskets, accounts, order checkout, and Stripe payment intents. The solution follows Onion Architecture, keeps payment credentials out of source control, and provisions the database through explicit EF Core migrations.

> **📚 Interactive API documentation:** <https://jvx2r8vdc8.apidog.io>
>
> The hosted docs are generated from this repository's OpenAPI contract (15 paths / 19 operations). Set a server URL such as `https://localhost:61213` in the docs environment before sending requests. In local development, Swagger UI is available at `/swagger` and the raw contract at `/swagger/v1/swagger.json`.

## Features

- **Catalog** — brands, types, search/filter/sort, paginated results, and a 60-second response cache.
- **Baskets** — per-user baskets stored in Redis with a sliding 7-day expiry.
- **Accounts** — ASP.NET Core Identity registration and login issuing JWT bearer tokens, plus profile address endpoints.
- **Orders** — server-side repricing with product and delivery snapshots; every read is scoped to the authenticated buyer.
- **Payments** — Stripe PaymentIntents built from the caller's basket, idempotent create/update, and signature-verified webhooks.
- **Quality** — 44 automated tests, nullable-aware OpenAPI schemas, explicit migrations, and no secrets in the repository.

## Tech stack

| Concern | Technology |
| --- | --- |
| Runtime | .NET 8, ASP.NET Core |
| Data | EF Core 8, SQL Server |
| Identity | ASP.NET Core Identity, JWT bearer authentication |
| Basket store | Redis (`StackExchange.Redis`) |
| Payments | Stripe PaymentIntents and webhooks (REST API) |
| Mapping | AutoMapper |
| API docs | Swashbuckle / OpenAPI 3 |
| Tests | xUnit, EF Core InMemory |

## Architecture

```
ECommerce.sln
├─ src/
│  ├─ ECommerce.Domain/          Entities, enums, and domain rules
│  ├─ ECommerce.Application/     Use cases, DTOs, specifications, service contracts
│  ├─ ECommerce.Infrastructure/  EF Core contexts, migrations, repositories, Redis, Stripe gateway
│  └─ ECommerce.API/             Controllers, authentication, caching, Swagger configuration
├─ tests/ECommerce.Tests/        Unit and HTTP-level tests
├─ tools/CatalogSampleLoader/    Local catalog seeder (refuses non-local databases)
└─ docs/catalog-seed/            Sample brands, types, and products JSON
```

Dependencies point inward: `API → Infrastructure → Application → Domain`. Application code depends on interfaces (`IUnitOfWork`, `IBasketRepository`, `IPaymentGateway`), and Infrastructure supplies SQL Server, Redis, and Stripe implementations.

## Getting started

### Prerequisites

- .NET 8 SDK
- SQL Server (LocalDB/Express or full) with permission to create the database
- Redis on `localhost:6379` (or a configured connection string) for basket endpoints
- Stripe CLI and a Stripe test account only if you are exercising payments

### 1. Restore and build

```powershell
dotnet tool restore
dotnet build ECommerce.sln
```

### 2. Configure secrets

Never commit credentials. Use User Secrets locally or environment variables in deployment.

```powershell
dotnet user-secrets set "Jwt:SigningKey" "REPLACE_WITH_A_RANDOM_LOCAL_VALUE_AT_LEAST_32_BYTES" --project src/ECommerce.API/ECommerce.API.csproj
dotnet user-secrets set "Stripe:SecretKey" "sk_test_REPLACE_WITH_YOUR_TEST_KEY" --project src/ECommerce.API/ECommerce.API.csproj
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_REPLACE_WITH_STRIPE_CLI_SECRET" --project src/ECommerce.API/ECommerce.API.csproj
```

The API refuses to start if `Jwt:SigningKey` is missing or shorter than 32 bytes.

### 3. Provision the database

There are two DbContexts (`StoreDbContext` for catalog and orders, `IdentityDbContext` for accounts) sharing one connection string. Migrations are explicit; API startup never applies them.

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=.;Database=ECommerceDb;Trusted_Connection=True;TrustServerCertificate=True"

dotnet ef database update --context StoreDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj

dotnet ef database update --context ECommerce.Infrastructure.Identity.IdentityDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj
```

The migrations create the catalog, order, and identity tables and seed three delivery methods:

| ID | Method | Delivery time | Price |
| --- | --- | --- | --- |
| 1 | Standard | 5–7 business days | 5.00 |
| 2 | Express | 1–2 business days | 10.00 |
| 3 | Pickup | Ready in 1 business day | 0.00 |

To add a migration later:

```powershell
dotnet ef migrations add AddCatalogChange --context StoreDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --output-dir Data/Migrations
dotnet ef migrations add AddIdentityChange --context ECommerce.Infrastructure.Identity.IdentityDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --output-dir Identity/Migrations
```

### 4. Load sample catalog data (optional)

The loader upserts brands and types by name and products by name, so it can be run repeatedly. It refuses non-local SQL Server data sources and never runs during API startup.

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=ECommerceDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet run --project tools/CatalogSampleLoader/CatalogSampleLoader.csproj -- --local
```

The sample set contains 13 products, 6 brands, and 4 types from `docs/catalog-seed/`; product images are served from `src/ECommerce.API/wwwroot/images/products/`.

### 5. Run the API

```powershell
$env:Jwt__SigningKey = "REPLACE_WITH_A_RANDOM_LOCAL_VALUE_AT_LEAST_32_BYTES"
dotnet run --project src/ECommerce.API/ECommerce.API.csproj
```

| URL | Purpose |
| --- | --- |
| `https://localhost:61213` | HTTPS endpoint (required for payment intents) |
| `http://localhost:61214` | HTTP endpoint used by Stripe CLI forwarding |
| `/swagger` | Swagger UI (Development only) |

## Configuration

Configuration keys can be supplied through `appsettings.json`, User Secrets, or environment variables using the standard `__` separator (for example `Jwt__SigningKey`).

| Key | Required | Default | Purpose |
| --- | --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Yes | Local SQL Server in `appsettings.json` | Catalog, orders, and identity storage |
| `ConnectionStrings:Redis` | Yes | `localhost:6379` | Basket storage |
| `Basket:TimeToLiveDays` | No | `7` | Basket expiry; refreshed on every write |
| `Jwt:SigningKey` | Yes | — | HMAC key, at least 32 bytes |
| `Jwt:Issuer` | No | `ECommerce.API` | Token issuer |
| `Jwt:Audience` | No | `ECommerce.Client` | Token audience |
| `Jwt:ExpirationMinutes` | No | `60` | Access-token lifetime |
| `CatalogImages:PublicBaseUrl` | No | `https://localhost:7180` | Public origin used for product image URLs |
| `Stripe:SecretKey` | Payments only | — | Stripe test/live secret key; missing → `503` |
| `Stripe:WebhookSecret` | Webhook only | — | Signing secret for webhook verification; missing → `503` |
| `Stripe:Currency` | No | `usd` | ISO currency for PaymentIntents |

## API overview

### Authentication

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | Anonymous | Creates an account and returns a JWT with the user profile |
| POST | `/api/auth/login` | Anonymous | Returns a JWT; invalid credentials return `401` |
| GET | `/api/auth/emailexists?email=` | Anonymous | Reports whether an email is registered |
| GET | `/api/auth/currentuser` | Bearer | Returns the caller's ID and email |
| GET | `/api/auth/address` | Bearer | Returns the caller's saved address |
| PUT | `/api/auth/address` | Bearer | Updates the caller's address |

### Baskets

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| GET | `/api/baskets` | Bearer | Returns the caller's basket; an empty basket is `{ "items": [] }` |
| PUT | `/api/baskets` | Bearer | Creates or replaces the basket and refreshes its TTL |
| DELETE | `/api/baskets` | Bearer | Deletes the basket; `204` whether or not one existed |

The basket owner is derived from the token's `sub`/`NameIdentifier` claim (`basket:{ownerId}` in Redis). Requests cannot choose an owner or key.

```json
{
  "items": [
    { "id": 1, "productName": "Classic T-Shirt", "pictureUrl": "/images/products/ClassicWhiteTShirt.jpeg", "price": 19.99, "quantity": 2 }
  ]
}
```

### Orders

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| POST | `/api/orders` | Bearer | **Legacy** non-payment checkout; returns `201` with the order |
| GET | `/api/orders` | Bearer | Lists the caller's orders |
| GET | `/api/orders/{id}` | Bearer | Returns one of the caller's orders, or `404` |
| GET | `/api/orders/deliveryMethods` | Anonymous | Lists delivery options |

`POST /api/orders` is kept for compatibility and stores no PaymentIntent. For card checkout use `POST /api/payments`, which reprices the basket, creates the payment-linked order, and clears the basket. Both paths delete the basket only after the order is saved.

Order responses contain the address snapshot, delivery snapshot, item snapshots (name, image, unit price, quantity), subtotal, total, order date, and status. Status values are `Pending`, `PaymentReceived`, and `PaymentFailed`.

### Catalog

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| GET | `/api/products` | Anonymous | Paged product list with brand and type names |
| GET | `/api/products/{id}` | Anonymous | Product detail, or `404` |
| GET | `/api/products/brands` | Anonymous | All brands |
| GET | `/api/products/types` | Anonymous | All types |

`GET /api/products` accepts `brandId`, `typeId`, `searchValue`, `sort` (`NameAsc`, `NameDesc`, `PriceAsc`, `PriceDesc`), `pageIndex`, and `pageSize`. `pageIndex` below 1 becomes 1, `pageSize` defaults to 5, and values above 10 are capped at 10.

### Payments

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| POST | `/api/payments` | Bearer + HTTPS | Creates or updates the caller's PaymentIntent |
| POST | `/api/payments/webhook` | Anonymous + `Stripe-Signature` | Applies verified Stripe events |

## Payment flow

The API never receives card numbers. The client confirms the card with Stripe.js using the returned `clientSecret`.

1. `PUT /api/baskets` with the desired items.
2. `POST /api/payments` with the delivery method and shipping address.
3. The server reads the basket from Redis, reloads current catalog and delivery prices, creates or updates a pending order, and calls Stripe.
4. The response returns `orderId`, `paymentIntentId`, `clientSecret`, `total`, and `currency`.
5. The client confirms payment; Stripe delivers `payment_intent.succeeded`, `payment_intent.payment_failed`, or `payment_intent.canceled` to the webhook.
6. The webhook moves the order from `Pending` to `PaymentReceived` or `PaymentFailed`.

```json
{
  "deliveryMethodId": 2,
  "shipToAddress": {
    "firstName": "Ada",
    "lastName": "Lovelace",
    "street": "1 Example Street",
    "city": "London",
    "country": "UK"
  }
}
```

Implementation guarantees:

- **Server repricing** — totals come from database prices, never from the client or the basket snapshot.
- **Basket retention** — the basket is deleted only after the order is persisted; if Stripe fails, the basket survives for a retry.
- **Idempotency** — Stripe requests send `Idempotency-Key: create-{orderId}` on create and `update-{intentId}-{amountMinor}` on update, so retries cannot open a second PaymentIntent.
- **One pending intent per buyer** — an existing pending order with a PaymentIntent is updated in place instead of creating a duplicate.
- **Terminal states are stable** — repeated webhook deliveries are safe and never overwrite a final outcome.
- **No card data** — only Stripe identifiers and amounts leave the API.

### Payment error responses

| Status | Meaning |
| --- | --- |
| `400` | Empty basket, invalid product/quantity, unknown delivery method, or an unrepresentable total |
| `401` | Missing or invalid bearer token |
| `426` | Request was not made over HTTPS (the client secret is never returned over plain HTTP) |
| `502` | Stripe was unreachable or rejected the PaymentIntent |
| `503` | `Stripe:SecretKey` is not configured |
| `500` | Unexpected server error |

### Stripe webhook

- `POST /api/payments/webhook` is anonymous but requires a valid `Stripe-Signature` header.
- The raw request body is verified against `Stripe:WebhookSecret` before anything is applied.
- Invalid signatures return `400` (ProblemDetails); a missing webhook secret returns `503`.
- Unknown PaymentIntent IDs are acknowledged with `200` to stop endless Stripe retries.
- Unrelated event types are acknowledged without changes.

For local test mode, forward Stripe CLI events to the HTTP port printed by the CLI:

```powershell
stripe listen --forward-to http://localhost:61214/api/payments/webhook
```

Store the ephemeral `whsec_...` secret the CLI prints in User Secrets as `Stripe:WebhookSecret`. Stripe CLI and webhook signatures are for test mode only.

## Testing

```powershell
dotnet test ECommerce.sln
```

The suite contains 44 tests covering catalog specifications and pagination, basket ownership and caching, order repricing and scoping, identity flows, payment security, Stripe gateway parsing/idempotency, and webhook handling. Tests use EF Core InMemory and HTTP-level route checks, so no SQL Server, Redis, Stripe account, or network access is required. The 44/44 result is the baseline for this branch.

## Operational notes

- **Migrations are manual** — run `dotnet ef database update` during deployment; the API will not create schemas at startup.
- **Order ownership is email-based** — orders are scoped to the email claim in the JWT. If account emails can change, historical order visibility follows the new email; this is an accepted design decision for the current scope.
- **Response caching is per instance** — catalog endpoints use a 60-second in-memory cache. Multi-instance deployments should swap in a shared cache provider.
- **Redis is required for baskets** — checkout cannot proceed if the basket store is unavailable.
- **Hosted images** — set `CatalogImages:PublicBaseUrl` to the public origin that serves `wwwroot`, otherwise image URLs point at the development host.
- **HTTPS for payments** — the 426 guard exists so client secrets are never issued over plain HTTP; use the HTTPS endpoint when calling `/api/payments`.
