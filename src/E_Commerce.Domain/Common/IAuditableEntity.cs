namespace E_Commerce.Domain.Common;

/// <summary>
/// What the audit interceptor and the soft-delete query filter need from an entity.
/// They work against this interface, so they apply to every entity without knowing its type.
/// </summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAt { get; }
    DateTimeOffset? UpdatedAt { get; }
    bool IsDeleted { get; }

    void MarkAsDeleted();
}