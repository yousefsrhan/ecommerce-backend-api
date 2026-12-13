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

The SQL Server database and catalog tables must be provisioned before calling the catalog endpoints. Swagger is enabled in the Development environment. Set `CatalogImages__PublicBaseUrl` to the public origin serving `src/ECommerce.API/wwwroot` so product image URLs use the correct host. The sample catalog JSON is in `docs/catalog-seed/`, and its image files are served from `src/ECommerce.API/wwwroot/images/products/`.

## Catalog endpoints

- `GET /api/products`
- `GET /api/products/{id}`
- `GET /api/products/brands`
- `GET /api/products/types`

Product list and detail queries include brand and type data through specifications. `GET /api/products` accepts optional `brandId`, `typeId`, and `searchValue` filters, `sort` (`NameAsc`, `NameDesc`, `PriceAsc`, `PriceDesc`), `pageIndex`, and `pageSize`. Results include `pageIndex`, `pageSize`, the filtered total `count`, and the current `data` slice. Page indexes below 1 are normalized to 1; page size defaults to 5 and is capped at 10.

Automated tests are in `tests/ECommerce.Tests`. They exercise specification queries against EF Core InMemory and HTTP route outcomes without a provisioned SQL Server.
