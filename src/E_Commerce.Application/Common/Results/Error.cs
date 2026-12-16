namespace E_Commerce.Application.Common.Results;

/// <summary>
/// The kind of failure. The API turns it into a status code: Validation is 400, NotFound is 404, Conflict is 409.
/// </summary>
public enum ErrorType { Failure, Validation, NotFound, Conflict, Unauthorized }

/// <summary>
/// An expected failure. <c>Code</c> is stable and for clients, <c>Description</c> is for people.
/// Expected failures are returned as values; exceptions are kept for unexpected problems.
/// </summary>
public sealed record Error(string Code, string Description, ErrorType Type);
