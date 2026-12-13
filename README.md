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

The generic repository does not eagerly load `ProductBrand` or `ProductType` navigation properties. Product DTO relationship names can therefore be `null` until Phase 03 adds specification based queries.

Automated tests are in `tests/ECommerce.Tests`. They exercise catalog service mapping and image URLs, along with HTTP route outcomes, without a provisioned SQL Server.
