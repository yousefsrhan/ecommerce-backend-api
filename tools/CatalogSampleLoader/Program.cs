using System.Text.Json;
using ECommerce.Domain.Entities.Products;
using ECommerce.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

if (args.Length != 1 || args[0] != "--local")
{
    Console.Error.WriteLine("Usage: dotnet run --project tools/CatalogSampleLoader -- --local");
    return 2;
}

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Set ConnectionStrings__DefaultConnection to a local development database.");
    return 2;
}

var dataSource = new SqlConnectionStringBuilder(connectionString).DataSource.Trim();
if (!(dataSource == "." || dataSource.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
      dataSource.Equals("(local)", StringComparison.OrdinalIgnoreCase) || dataSource.StartsWith(".\\", StringComparison.OrdinalIgnoreCase) ||
      dataSource.StartsWith("localhost\\", StringComparison.OrdinalIgnoreCase) || dataSource.StartsWith("(local)\\", StringComparison.OrdinalIgnoreCase)))
{
    Console.Error.WriteLine("The sample catalog loader only accepts a local SQL Server data source.");
    return 2;
}

var seedDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "catalog-seed"));
var options = new DbContextOptionsBuilder<StoreDbContext>().UseSqlServer(connectionString).Options;
await using var db = new StoreDbContext(options);
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var brands = JsonSerializer.Deserialize<List<NamedRow>>(await File.ReadAllTextAsync(Path.Combine(seedDirectory, "brands.json")), jsonOptions)!;
var types = JsonSerializer.Deserialize<List<NamedRow>>(await File.ReadAllTextAsync(Path.Combine(seedDirectory, "types.json")), jsonOptions)!;
var products = JsonSerializer.Deserialize<List<ProductRow>>(await File.ReadAllTextAsync(Path.Combine(seedDirectory, "products.json")), jsonOptions)!;

foreach (var row in brands)
    if (!await db.ProductBrands.AnyAsync(x => x.Name == row.Name)) db.ProductBrands.Add(new ProductBrand { Name = row.Name });
foreach (var row in types)
    if (!await db.ProductTypes.AnyAsync(x => x.Name == row.Name)) db.ProductTypes.Add(new ProductType { Name = row.Name });
await db.SaveChangesAsync();
var brandMap = await db.ProductBrands.ToDictionaryAsync(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
var typeMap = await db.ProductTypes.ToDictionaryAsync(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
var current = await db.Products.ToListAsync();
for (var i = 0; i < products.Count; i++)
{
    var row = products[i];
    if (row.BrandId < 1 || row.BrandId > brands.Count || row.TypeId < 1 || row.TypeId > types.Count)
        throw new InvalidDataException($"Sample product {row.Name} references a missing brand or type index.");
    var product = current.FirstOrDefault(p => p.Name == row.Name) ?? new Product();
    product.Name = row.Name;
    product.Description = row.Description;
    product.PictureUrl = row.PictureUrl;
    product.Price = row.Price;
    product.BrandId = brandMap[brands[row.BrandId - 1].Name];
    product.TypeId = typeMap[types[row.TypeId - 1].Name];
    if (product.Id == 0) db.Products.Add(product);
}
await db.SaveChangesAsync();
Console.WriteLine($"Loaded {brands.Count} brands, {types.Count} types, and {products.Count} products into the local catalog.");
return 0;

sealed record NamedRow(string Name);
sealed record ProductRow(string Name, string Description, decimal Price, string PictureUrl, int TypeId, int BrandId);
