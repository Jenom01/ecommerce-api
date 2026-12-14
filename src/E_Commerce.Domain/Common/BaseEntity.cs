namespace E_Commerce.Domain.Common;

/// <summary>
/// Base class of every database entity: an Id, audit dates and a soft-delete flag.
/// It is generic so each entity chooses its own key type. Setters are protected or private,
/// so only the entity itself (or EF Core) can change its state.
/// </summary>
public abstract class BaseEntity<TKey> : IAuditableEntity
{
    public TKey Id { get; protected set; } = default!;
    public DateTimeOffset CreatedAt { get; protected set; }
    public DateTimeOffset? UpdatedAt { get; protected set; }
    public bool IsDeleted { get; private set; }

    /// <summary>
    /// Soft delete: flags the row instead of removing it. The global query filter in
    /// <c>StoreDbContext</c> then hides it. Calling it twice does nothing.
    /// </summary>
    public void MarkAsDeleted()
    {
        if (IsDeleted) return;

        IsDeleted = true;
    }
}
