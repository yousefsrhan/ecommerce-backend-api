# Ecommerce Backend API

The cumulative ASP.NET ecommerce backend is organized as an Onion Architecture solution:

- `ECommerce.Domain` contains the catalog entities.
- `ECommerce.Application` defines catalog read contracts.
- `ECommerce.Infrastructure` implements the contracts with EF Core and SQL Server.
- `ECommerce.API` hosts the HTTP endpoints.

## Run

The API targets .NET 8. Set `ConnectionStrings__DefaultConnection` to a SQL Server connection string, then run:

```powershell
dotnet build ECommerce.sln
dotnet run --project src/ECommerce.API/ECommerce.API.csproj
```

Before calling the catalog and order endpoints, provision the SQL Server schema with the included EF Core migrations for `StoreDbContext` (catalog and orders) and `IdentityDbContext` (accounts). From the repository root, install the pinned EF command-line tool, configure the connection string for the local SQL Server, and explicitly apply both schemas:

```powershell
dotnet tool restore
$env:ConnectionStrings__DefaultConnection = "Server=.;Database=ECommerceDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet ef database update --context StoreDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj
dotnet ef database update --context ECommerce.Infrastructure.Identity.IdentityDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj
```

Replace the example connection string with the target SQL Server and database. The configured SQL login must be allowed to create the database and tables. The tooling uses `ConnectionStrings__DefaultConnection` directly and does not start the API. Applying migrations is deliberately an explicit operator/developer action; API startup does not migrate databases. To scaffold future changes, use the corresponding context and output folder:

```powershell
dotnet ef migrations add AddCatalogChange --context StoreDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --output-dir Data/Migrations
dotnet ef migrations add AddIdentityChange --context ECommerce.Infrastructure.Identity.IdentityDbContext --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --startup-project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj --output-dir Identity/Migrations
```

Swagger is enabled in the Development environment. Set `CatalogImages__PublicBaseUrl` to the public origin serving `src/ECommerce.API/wwwroot` so product image URLs use the correct host. The sample catalog JSON is in `docs/catalog-seed/`, and its image files are served from `src/ECommerce.API/wwwroot/images/products/`.

The Identity tables use the same SQL Server connection and must also be provisioned for account routes. Set `Jwt__SigningKey` through a secret store or environment variable to a random value of at least 32 bytes; also configure `Jwt__Issuer` and `Jwt__Audience` for the deployment. No signing key is stored in this repository. The development cache uses `IDistributedCache` backed by in-memory storage and can be replaced with a shared distributed provider for multi-instance deployments.

The `StoreDbContext` schema includes the order tables and deterministic delivery methods (Standard, Express, and Pickup). EF migrations are explicit; API startup does not apply them. Apply `StoreDbContext` migrations with the command above before using checkout.

## Basket endpoints

All basket routes require a valid bearer token. The API derives the basket owner from the validated token's `sub` claim (or its mapped `NameIdentifier` claim) and uses it for Redis ownership. Requests do not accept a basket or owner ID, so a caller can access only the basket for their authenticated identity.

- `GET /api/baskets` returns the caller's basket. If no basket exists, it returns `200` with `{ "items": [] }` and does not create a Redis entry.
- `PUT /api/baskets` creates or replaces the caller's basket and returns `200` with the saved contents. The body contains `items` only; it cannot select an owner or Redis key.
- `DELETE /api/baskets` deletes the caller's basket and returns `204 No Content`, whether or not a basket existed.

Example PUT body:

```json
{
  "items": [
    { "id": 1, "productName": "Classic T-Shirt", "pictureUrl": "/images/products/ClassicWhiteTShirt.jpeg", "price": 19.99, "quantity": 2 }
  ]
}
```

Redis uses `ConnectionStrings__Redis` for its connection string and defaults to `localhost:6379`. Basket expiry is controlled by `Basket__TimeToLiveDays`, which defaults to 7 days. Each successful PUT refreshes the TTL. Set both values through environment-specific configuration for deployed environments.

## Order and checkout endpoints

- `GET /api/orders/deliveryMethods` returns available delivery choices and does not require authentication.
- `POST /api/orders`, `GET /api/orders`, and `GET /api/orders/{id}` require a bearer token. The API uses the token subject as the caller's basket key and the token email as the order owner; clients cannot submit either identity.
- Create-order JSON contains `deliveryMethodId` and `shipToAddress` (`firstName`, `lastName`, `street`, `city`, `country`). The caller's non-empty basket is read from Redis. Product IDs and positive quantities are validated, current catalog prices and product descriptions are snapshotted, subtotal and delivery-inclusive total are calculated on the server, and the basket is deleted only after the order save succeeds.
- Order detail and list queries are scoped to the authenticated email. The response includes the address snapshot, selected delivery method, item snapshots, subtotal, total, date, and status.

## Catalog endpoints

- `GET /api/products`
- `GET /api/products/{id}`
- `GET /api/products/brands`
- `GET /api/products/types`
- `POST /api/auth/register` and `POST /api/auth/login`
- `GET /api/auth/emailexists?email=...`
- `GET /api/auth/currentuser`, `GET /api/auth/address`, and `PUT /api/auth/address` (Bearer token required)

Product list and detail queries include brand and type data through specifications. `GET /api/products` accepts optional `brandId`, `typeId`, and `searchValue` filters, `sort` (`NameAsc`, `NameDesc`, `PriceAsc`, `PriceDesc`), `pageIndex`, and `pageSize`. Results include `pageIndex`, `pageSize`, the filtered total `count`, and the current `data` slice. Page indexes below 1 are normalized to 1; page size defaults to 5 and is capped at 10.

Automated tests are in `tests/ECommerce.Tests`. They exercise specification queries against EF Core InMemory and HTTP route outcomes without a provisioned SQL Server.
