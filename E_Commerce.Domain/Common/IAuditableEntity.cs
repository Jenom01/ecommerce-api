namespace E_Commerce.Domain.Common
{
    public interface IAuditableEntity
    {
        public DateTimeOffset CreatedAt { get; }
        public DateTimeOffset? UpdatedAt { get; }
        bool IsDeleted { get; }

        void MarkAsDeleted();
    }
}