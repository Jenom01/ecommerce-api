namespace E_Commerce.Domain.Common;

public interface IAuditableEntity
{
    DateTimeOffset CreatedAt { get; }
    DateTimeOffset? UpdatedAt { get; }
    bool IsDeleted { get; }

    void MarkAsDeleted();
}