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

The SQL Server database and catalog tables must be provisioned before calling the catalog endpoints. Swagger is enabled in the Development environment.

## Catalog endpoints

- `GET /api/products`
- `GET /api/products/{id}`
- `GET /api/products/brands`
- `GET /api/products/types`
