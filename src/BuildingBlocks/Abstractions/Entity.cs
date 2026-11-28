namespace AegisPay.BuildingBlocks.Abstractions;

/// <summary>
/// Base class for entities with identity-based equality (OOP encapsulation &amp; value/entity distinction).
/// </summary>
public abstract class Entity : IEquatable<Entity>
{
    public Guid Id { get; protected init; }

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Entity identity cannot be empty.", nameof(id));
        }

        Id = id;
    }

    protected Entity()
    {
    }

    public override bool Equals(object? obj) => obj is Entity other && Equals(other);

    public bool Equals(Entity? other)
    {
        if (other is null || other.GetType() != GetType())
        {
            return false;
        }

        return ReferenceEquals(this, other) || Id == other.Id;
    }

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity? left, Entity? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(Entity? left, Entity? right) => !(left == right);
}
