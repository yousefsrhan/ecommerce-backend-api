using ECommerce.Application.Baskets;
using ECommerce.Application.Orders;
using ECommerce.Application.Persistence;
using ECommerce.Application.Specifications;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Entities.Orders;
using ECommerce.Domain.Entities.Products;
using ECommerce.Infrastructure.Data;
using ECommerce.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests;

public sealed class OrderServiceTests
{
    [Fact]
    public async Task Buyer_order_queries_include_persisted_item_snapshots()
    {
        var options = new DbContextOptionsBuilder<StoreDbContext>()
            .UseInMemoryDatabase($"orders-{Guid.NewGuid():N}").Options;
        await using var context = new StoreDbContext(options);
        var delivery = new DeliveryMethod { Id = 1, ShortName = "Standard", Description = "Standard", DeliveryTime = "5 days", Price = 5m };
        var order = new Order("buyer@example.com", new OrderAddress
        {
            FirstName = "Ada", LastName = "Lovelace", Street = "12 Example Street", City = "London", Country = "UK"
        }, [new OrderItem
        {
            Quantity = 2, Price = 9m,
            Product = new ProductItemOrdered { ProductId = 7, ProductName = "Snapshot", PictureUrl = "/snapshot.jpg" }
        }], delivery, 18m);
        context.Add(delivery);
        context.Add(order);
        await context.SaveChangesAsync();

        var repository = new GenericRepository<Order, Guid>(context);
        var found = await repository.GetByIdAsync(new OrderForBuyerSpecification(order.Id, "buyer@example.com"));

        Assert.NotNull(found);
        var item = Assert.Single(found.Items);
        Assert.Equal("Snapshot", item.Product.ProductName);
        Assert.Equal("/snapshot.jpg", item.Product.PictureUrl);
        Assert.Equal("Standard", found.DeliveryMethod.ShortName);
    }

    [Fact]
    public async Task Checkout_uses_catalog_prices_and_preserves_order_snapshots()
    {
        var fixture = new OrderFixture(saveCount: 1);
        fixture.AddProduct(2, "Current name", "/current.jpg", 12.50m);
        fixture.Basket.Set("caller-1", [new BasketItemDto(2, "Forged name", "/forged.jpg", 0.01m, 3)]);

        var result = await fixture.Service.CreateAsync("caller-1", "buyer@example.com", fixture.Request);

        Assert.True(result.Succeeded);
        Assert.Equal(37.50m, result.Value!.SubTotal);
        Assert.Equal(47.50m, result.Value.Total);
        Assert.Equal("Current name", result.Value.Items.Single().ProductName);
        Assert.Equal("/current.jpg", result.Value.Items.Single().PictureUrl);
        Assert.Equal(12.50m, result.Value.Items.Single().Price);
        Assert.Equal("Ada", result.Value.ShipToAddress.FirstName);
        Assert.Equal("Express", result.Value.DeliveryMethod.ShortName);
        Assert.DoesNotContain("caller-1", fixture.Basket.Values);
    }

    [Fact]
    public async Task Order_queries_are_limited_to_authenticated_buyer()
    {
        var fixture = new OrderFixture(saveCount: 1);
        fixture.AddProduct(1, "Item", "/item.jpg", 5m);
        fixture.Basket.Set("one", [new BasketItemDto(1, "Item", "/item.jpg", 5m, 1)]);
        var first = await fixture.Service.CreateAsync("one", "one@example.com", fixture.Request);
        fixture.Basket.Set("two", [new BasketItemDto(1, "Item", "/item.jpg", 5m, 1)]);
        var second = await fixture.Service.CreateAsync("two", "two@example.com", fixture.Request);

        var firstOrders = await fixture.Service.GetForBuyerAsync("one@example.com");
        var otherBuyerOrder = await fixture.Service.GetForBuyerAsync(second.Value!.Id, "one@example.com");

        Assert.Single(firstOrders);
        Assert.Equal(first.Value!.Id, firstOrders[0].Id);
        Assert.Null(otherBuyerOrder);
    }

    [Fact]
    public async Task Checkout_rejects_stale_basket_product_and_keeps_basket()
    {
        var fixture = new OrderFixture(saveCount: 1);
        fixture.Basket.Set("caller-1", [new BasketItemDto(404, "Stale", "/old.jpg", 1m, 1)]);

        var result = await fixture.Service.CreateAsync("caller-1", "buyer@example.com", fixture.Request);

        Assert.False(result.Succeeded);
        Assert.Equal(OrderErrorKind.Validation, result.Error!.Kind);
        Assert.Single(fixture.Basket.Values["caller-1"].Items);
        Assert.Empty(fixture.Orders.Items);
    }

    [Fact]
    public async Task Basket_is_retained_when_order_save_returns_no_changes()
    {
        var fixture = new OrderFixture(saveCount: 0);
        fixture.AddProduct(1, "Item", "/item.jpg", 5m);
        fixture.Basket.Set("caller-1", [new BasketItemDto(1, "Item", "/item.jpg", 5m, 1)]);

        var result = await fixture.Service.CreateAsync("caller-1", "buyer@example.com", fixture.Request);

        Assert.False(result.Succeeded);
        Assert.Equal(OrderErrorKind.Persistence, result.Error!.Kind);
        Assert.Single(fixture.Basket.Values["caller-1"].Items);
    }

    [Fact]
    public async Task Basket_is_retained_when_order_persistence_throws()
    {
        var fixture = new OrderFixture(saveCount: 1, persistenceThrows: true);
        fixture.AddProduct(1, "Item", "/item.jpg", 5m);
        fixture.Basket.Set("caller-1", [new BasketItemDto(1, "Item", "/item.jpg", 5m, 1)]);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.CreateAsync("caller-1", "buyer@example.com", fixture.Request));

        Assert.Single(fixture.Basket.Values["caller-1"].Items);
    }

    private sealed class OrderFixture
    {
        public readonly FakeBasketRepository Basket = new();
        public readonly FakeRepository<Order, Guid> Orders = new();
        public readonly FakeRepository<Product, int> Products = new();
        public readonly FakeRepository<DeliveryMethod, int> Delivery = new();
        public readonly IOrderService Service;
        public readonly CreateOrderRequest Request = new(2, new("Ada", "Lovelace", "12 Example Street", "London", "UK"));

        public OrderFixture(int saveCount, bool persistenceThrows = false)
        {
            Delivery.Items.Add(new DeliveryMethod { Id = 2, ShortName = "Express", Description = "Express", DeliveryTime = "1-2 days", Price = 10m });
            Service = new OrderService(new FakeUnitOfWork(this, saveCount, persistenceThrows), Basket);
        }

        public void AddProduct(int id, string name, string image, decimal price) =>
            Products.Items.Add(new Product { Id = id, Name = name, PictureUrl = image, Price = price });
    }

    private sealed class FakeUnitOfWork(OrderFixture fixture, int saveCount, bool persistenceThrows) : IUnitOfWork
    {
        public IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>() where TEntity : BaseEntity<TKey> where TKey : notnull
        {
            object repository = typeof(TEntity) == typeof(Product) ? fixture.Products
                : typeof(TEntity) == typeof(Order) ? fixture.Orders
                : typeof(TEntity) == typeof(DeliveryMethod) ? fixture.Delivery
                : throw new InvalidOperationException($"Unexpected entity type {typeof(TEntity)}");
            return (IGenericRepository<TEntity, TKey>)repository;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => persistenceThrows
            ? Task.FromException<int>(new InvalidOperationException("Persistence failed."))
            : Task.FromResult(saveCount);
    }

    private sealed class FakeRepository<TEntity, TKey> : IGenericRepository<TEntity, TKey>
        where TEntity : BaseEntity<TKey> where TKey : notnull
    {
        public List<TEntity> Items { get; } = [];
        public Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(item => EqualityComparer<TKey>.Default.Equals(item.Id, id)));
        public Task<TEntity?> GetByIdAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken = default) =>
            Task.FromResult(Apply(specification).FirstOrDefault());
        public Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TEntity>>(Items.ToArray());
        public Task<IReadOnlyList<TEntity>> GetAllAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TEntity>>(Apply(specification).ToArray());
        public Task<int> CountAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken = default) => Task.FromResult(Apply(specification).Count());
        public void Add(TEntity entity) => Items.Add(entity);
        public void Update(TEntity entity) { }
        public void Delete(TEntity entity) => Items.Remove(entity);
        private IEnumerable<TEntity> Apply(ISpecification<TEntity> specification) => specification.Criteria is null ? Items : Items.Where(specification.Criteria.Compile());
    }

    private sealed class FakeBasketRepository : IBasketRepository
    {
        public Dictionary<string, BasketContentsDto> Values { get; } = [];
        public void Set(string owner, IReadOnlyList<BasketItemDto> items) => Values[owner] = new BasketContentsDto { Items = items };
        public Task<BasketContentsDto?> GetAsync(string ownerId, CancellationToken cancellationToken = default) => Task.FromResult(Values.GetValueOrDefault(ownerId));
        public Task SetAsync(string ownerId, BasketContentsDto contents, TimeSpan timeToLive, CancellationToken cancellationToken = default) { Values[ownerId] = contents; return Task.CompletedTask; }
        public Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default) { Values.Remove(ownerId); return Task.CompletedTask; }
    }
}
