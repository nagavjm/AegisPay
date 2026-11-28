using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Infrastructure;
using AegisPay.Order.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.UnitTests;

public sealed class AuditingInterceptorTests
{
    private sealed class FixedTimeProvider(DateTimeOffset fixedUtc) : TimeProvider
    {
        private DateTimeOffset _now = fixedUtc;
        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private sealed class TestAuditableEntity : AuditableAggregateRoot
    {
        public TestAuditableEntity(Guid id, string name) : base(id) => Name = name;
        public string Name { get; set; }
    }

    private sealed class TestAuditDbContext(DbContextOptions<TestAuditDbContext> options) : DbContext(options)
    {
        public DbSet<TestAuditableEntity> Items => Set<TestAuditableEntity>();
    }

    [Fact]
    public async Task SavingChangesAsync_StampsCreatedAndUpdatedUtc_UsingTimeProvider()
    {
        var start = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(start);
        var interceptor = new AuditingInterceptor(clock);

        var options = new DbContextOptionsBuilder<TestAuditDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new TestAuditDbContext(options);
        var entity = new TestAuditableEntity(Guid.NewGuid(), "Initial");
        db.Items.Add(entity);
        await db.SaveChangesAsync(CancellationToken.None);

        Assert.Equal(start.UtcDateTime, entity.CreatedAtUtc);
        Assert.Null(entity.UpdatedAtUtc);

        clock.Advance(TimeSpan.FromMinutes(15));
        entity.Name = "Updated";
        await db.SaveChangesAsync(CancellationToken.None);

        Assert.Equal(start.UtcDateTime, entity.CreatedAtUtc);
        Assert.Equal(start.AddMinutes(15).UtcDateTime, entity.UpdatedAtUtc);
    }

    [Fact]
    public void AddOrderInfrastructure_RegistersExpectedDILifetimes()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:OrderDb"] = "Server=(localdb)\\mssqllocaldb;Database=AegisPayOrderTest;Trusted_Connection=True;"
            })
            .Build();

        services.AddOrderInfrastructure(config);

        using var provider = services.BuildServiceProvider();
        var t1 = provider.GetRequiredService<TimeProvider>();
        var t2 = provider.GetRequiredService<TimeProvider>();
        Assert.Same(t1, t2); // Singleton

        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();
        var uow1 = scope1.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var uow2 = scope2.ServiceProvider.GetRequiredService<IUnitOfWork>();
        Assert.NotSame(uow1, uow2); // Scoped
    }
}
