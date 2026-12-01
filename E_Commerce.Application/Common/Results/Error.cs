namespace E_Commerce.Application.Common.Results
{
    public enum ErrorType { Failure, Validation, NotFound, Conflict }

    public sealed record Error(string Code, string Description, ErrorType Type);
}
