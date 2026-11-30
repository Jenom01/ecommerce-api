namespace E_Commerce.Domain.Common
{
    public abstract class BaseEntity<TKey> : IAuditableEntity
    {
        public TKey Id { get; protected set; } = default!;
        public DateTimeOffset CreatedAt { get; protected set; }
        public DateTimeOffset? UpdatedAt { get; protected set; }
        public bool IsDeleted { get; private set; }

        public void MarkAsDeleted()
        {
            if (IsDeleted) return;

            IsDeleted = true;
        }
    }
}
