namespace E_Commerce.Domain.Contracts;

/// <summary>
/// Thrown by <see cref="IUnitOfWork.SaveChangesAsync"/> when the row was changed by someone else after
/// it was loaded (two requests changing the same order at the same moment). Nothing was saved. The
/// caller can reload the entity and try again, or let the request fail so the sender retries it.
/// Like <see cref="UniqueConstraintViolationException"/>, it exists so the Application layer does not
/// need to know about EF Core exceptions.
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception inner)
    : Exception(message, inner);