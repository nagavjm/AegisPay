using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.UnitTests;

public sealed class AbstractionsTests
{
    private sealed record DummyEvent(Guid EventId, DateTime OccurredOnUtc) : IDomainEvent;

    private sealed class DummyAggregate : AggregateRoot
    {
        public DummyAggregate(Guid id) : base(id) { }

        public void TriggerEvent() =>
            RaiseDomainEvent(new DummyEvent(Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void Entities_WithSameIdAndType_AreEqual()
    {
        var id = Guid.NewGuid();
        var first = new DummyAggregate(id);
        var second = new DummyAggregate(id);

        Assert.Equal(first, second);
        Assert.True(first == second);
    }

    [Fact]
    public void Entity_WithEmptyGuid_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new DummyAggregate(Guid.Empty));
    }

    [Fact]
    public void AggregateRoot_RaisesAndClearsDomainEvents()
    {
        var aggregate = new DummyAggregate(Guid.NewGuid());
        aggregate.TriggerEvent();

        Assert.Single(aggregate.DomainEvents);

        aggregate.ClearDomainEvents();
        Assert.Empty(aggregate.DomainEvents);
    }

    [Fact]
    public void Result_SuccessAndFailure_BehaveAsExpected()
    {
        var ok = Result.Success(42);
        Assert.True(ok.IsSuccess);
        Assert.Equal(42, ok.Value);

        var fail = Result.Failure<int>(new Error("INVALID_AMOUNT", "Amount must be positive."));
        Assert.True(fail.IsFailure);
        Assert.Equal("INVALID_AMOUNT", fail.Error.Code);
        Assert.Throws<InvalidOperationException>(() => _ = fail.Value);
    }
}
