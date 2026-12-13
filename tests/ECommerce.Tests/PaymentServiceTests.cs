using ECommerce.Application.Baskets;
using ECommerce.Application.Payments;
using ECommerce.Application.Persistence;
using ECommerce.Application.Specifications;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Entities.Orders;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Tests;

public sealed class PaymentServiceTests
{
    [Fact]
    public async Task Payment_uses_callers_basket_and_reprices_items_and_delivery()
    {
        var fixture = new Fixture();
        fixture.Baskets.Values["owner-a"] = new BasketContentsDto { Items = [new(1, "forged", "bad", 0.01m, 2)] };
        fixture.Products.Items.Add(new Product { Id = 1, Name = "Current", PictureUrl = "/current.jpg", Price = 20m });
        fixture.Delivery.Items.Add(new DeliveryMethod { Id = 2, ShortName = "Express", Description = "Express", DeliveryTime = "Tomorrow", Price = 10m });

        var response = await fixture.Service.CreateOrUpdateAsync("owner-a", "a@example.com", fixture.Request, default);
        var unauthorizedOwnerBasket = await fixture.Service.CreateOrUpdateAsync("owner-b", "b@example.com", fixture.Request, default);

        Assert.NotNull(response);
        Assert.Equal(5000, fixture.Gateway.LastAmountMinor);
        Assert.Equal("secret-pi_test", response.ClientSecret);
        Assert.Equal(50m, response.Total);
        Assert.Null(unauthorizedOwnerBasket);
        var order = Assert.Single(fixture.Orders.Items);
        Assert.Equal("pi_test", order.PaymentIntentId);
        Assert.Equal("Current", order.Items.Single().Product.ProductName);
        Assert.Equal("/current.jpg", order.Items.Single().Product.PictureUrl);
        Assert.Equal(20m, order.Items.Single().Price);
        Assert.False(fixture.Baskets.Values.ContainsKey("owner-a"), "the basket should be cleared once the order is saved");
    }

    [Fact]
    public async Task Gateway_failure_keeps_the_basket_for_a_retry()
    {
        var fixture = new Fixture();
        fixture.Baskets.Values["owner-a"] = new BasketContentsDto { Items = [new(1, "Item", "/item.jpg", 20m, 1)] };
        fixture.Products.Items.Add(new Product { Id = 1, Name = "Item", PictureUrl = "/item.jpg", Price = 20m });
        fixture.Delivery.Items.Add(new DeliveryMethod { Id = 2, ShortName = "Express", Description = "Express", DeliveryTime = "Tomorrow", Price = 10m });
        fixture.Gateway.FailCreate = true;

        await Assert.ThrowsAsync<PaymentGatewayException>(() => fixture.Service.CreateOrUpdateAsync("owner-a", "a@example.com", fixture.Request, default));

        Assert.True(fixture.Baskets.Values.ContainsKey("owner-a"));
        Assert.Empty(fixture.Orders.Items);
    }

    [Fact]
    public async Task Repeated_payment_request_updates_existing_pending_intent_with_current_total()
    {
        var fixture = new Fixture();
        fixture.Baskets.Values["owner-a"] = new BasketContentsDto { Items = [new(1, "Item", "/old.jpg", 99m, 1)] };
        fixture.Products.Items.Add(new Product { Id = 1, Name = "Item", PictureUrl = "/new.jpg", Price = 25m });
        fixture.Delivery.Items.Add(new DeliveryMethod { Id = 2, ShortName = "Express", Description = "Express", DeliveryTime = "Tomorrow", Price = 10m });
        var existingOrder = new Order("a@example.com", new OrderAddress(), [], new DeliveryMethod { Id = 2 }, 1m) { PaymentIntentId = "pi_existing" };
        fixture.Orders.Items.Add(existingOrder);

        var response = await fixture.Service.CreateOrUpdateAsync("owner-a", "a@example.com", fixture.Request, default);

        Assert.Equal("pi_existing", response!.PaymentIntentId);
        Assert.Equal(3500, fixture.Gateway.LastAmountMinor);
        Assert.Equal(1, fixture.Gateway.UpdateCalls);
        Assert.Equal(25m, existingOrder.SubTotal);
        Assert.Equal("/new.jpg", existingOrder.Items.Single().Product.PictureUrl);
    }

    [Fact]
    public async Task Webhook_outcomes_map_to_linked_order_and_retries_are_idempotent()
    {
        var fixture = new Fixture();
        var order = new Order("buyer@example.com", new OrderAddress(), [], new DeliveryMethod { Id = 2 }, 0m) { PaymentIntentId = "pi_linked" };
        fixture.Orders.Items.Add(order);

        Assert.True(await fixture.Service.ApplyPaymentEventAsync("pi_linked", true, default));
        Assert.True(await fixture.Service.ApplyPaymentEventAsync("pi_linked", false, default));
        Assert.False(await fixture.Service.ApplyPaymentEventAsync("pi_unknown", true, default));

        Assert.Equal(OrderStatus.PaymentReceived, order.Status);
        Assert.Equal(1, fixture.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Failed_and_canceled_event_outcome_marks_pending_order_failed()
    {
        var fixture = new Fixture();
        var order = new Order("buyer@example.com", new OrderAddress(), [], new DeliveryMethod { Id = 2 }, 0m) { PaymentIntentId = "pi_failed" };
        fixture.Orders.Items.Add(order);

        Assert.True(await fixture.Service.ApplyPaymentEventAsync("pi_failed", false, default));
        Assert.Equal(OrderStatus.PaymentFailed, order.Status);
    }

    private sealed class Fixture
    {
        public readonly Repo<Order, Guid> Orders = new();
        public readonly Repo<Product, int> Products = new();
        public readonly Repo<DeliveryMethod, int> Delivery = new();
        public readonly Baskets Baskets = new();
        public readonly Gateway Gateway = new();
        public readonly UnitOfWork UnitOfWork;
        public readonly IPaymentService Service;
        public readonly CreatePaymentRequest Request = new(2, new("Ada", "Lovelace", "1 Street", "London", "UK"));

        public Fixture()
        {
            UnitOfWork = new UnitOfWork(this);
            Service = new PaymentService(UnitOfWork, Baskets, Gateway, "usd");
        }
    }

    private sealed class UnitOfWork(Fixture fixture) : IUnitOfWork
    {
        public int SaveCount { get; private set; }
        public IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>() where TEntity : BaseEntity<TKey> where TKey : notnull =>
            (IGenericRepository<TEntity, TKey>)(object)(typeof(TEntity) == typeof(Order) ? fixture.Orders : typeof(TEntity) == typeof(Product) ? fixture.Products : typeof(TEntity) == typeof(DeliveryMethod) ? fixture.Delivery : throw new InvalidOperationException());
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { SaveCount++; return Task.FromResult(1); }
    }

    private sealed class Repo<TEntity, TKey> : IGenericRepository<TEntity, TKey> where TEntity : BaseEntity<TKey> where TKey : notnull
    {
        public List<TEntity> Items { get; } = [];
        public Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default) => Task.FromResult(Items.FirstOrDefault(x => EqualityComparer<TKey>.Default.Equals(x.Id, id)));
        public Task<TEntity?> GetByIdAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken = default) => Task.FromResult(Apply(specification).FirstOrDefault());
        public Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TEntity>>(Items);
        public Task<IReadOnlyList<TEntity>> GetAllAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TEntity>>(Apply(specification).ToArray());
        public Task<int> CountAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken = default) => Task.FromResult(Apply(specification).Count());
        public void Add(TEntity entity) => Items.Add(entity);
        public void Update(TEntity entity) { }
        public void Delete(TEntity entity) => Items.Remove(entity);
        private IEnumerable<TEntity> Apply(ISpecification<TEntity> specification) => specification.Criteria is null ? Items : Items.Where(specification.Criteria.Compile());
    }

    private sealed class Baskets : IBasketRepository
    {
        public Dictionary<string, BasketContentsDto> Values { get; } = [];
        public Task<BasketContentsDto?> GetAsync(string ownerId, CancellationToken cancellationToken = default) => Task.FromResult(Values.GetValueOrDefault(ownerId));
        public Task SetAsync(string ownerId, BasketContentsDto contents, TimeSpan timeToLive, CancellationToken cancellationToken = default) { Values[ownerId] = contents; return Task.CompletedTask; }
        public Task DeleteAsync(string ownerId, CancellationToken cancellationToken = default) { Values.Remove(ownerId); return Task.CompletedTask; }
    }

    private sealed class Gateway : IPaymentGateway
    {
        public long LastAmountMinor { get; private set; }
        public int UpdateCalls { get; private set; }
        public bool FailCreate { get; set; }
        public Task<PaymentIntentResult> CreateAsync(long amountMinor, string currency, string orderId, CancellationToken cancellationToken)
        {
            if (FailCreate) throw new PaymentGatewayException("provider rejected the request");
            LastAmountMinor = amountMinor;
            return Task.FromResult(new PaymentIntentResult("pi_test", "secret-pi_test"));
        }
        public Task<PaymentIntentResult> UpdateAsync(long amountMinor, string currency, string paymentIntentId, CancellationToken cancellationToken) { LastAmountMinor = amountMinor; UpdateCalls++; return Task.FromResult(new PaymentIntentResult(paymentIntentId, "secret-updated")); }
    }
}
