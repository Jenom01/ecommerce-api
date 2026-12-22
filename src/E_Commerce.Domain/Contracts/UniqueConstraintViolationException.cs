namespace E_Commerce.Domain.Contracts;

/// <summary>
/// Thrown by <see cref="IUnitOfWork.SaveChangesAsync"/> when the database refuses a write because it would
/// break a unique index. It exists so the Application layer can recognise "somebody else got there first"
/// (two identical requests at the same moment) without referencing EF Core or SQL Server types.
/// Only unique violations are translated; every other database error keeps its own exception.
/// </summary>
public sealed class UniqueConstraintViolationException(string message, Exception inner)
    : Exception(message, inner);
