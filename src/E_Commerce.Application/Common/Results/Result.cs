namespace E_Commerce.Application.Common.Results;

public sealed record Success;

public union Result(Success, Error);

public union Result<T>(T, Error) where T : notnull;
