namespace E_Commerce.Application.Common.Results;

/// <summary>
/// The "no data" success value, for operations that return nothing, such as delete.
/// </summary>
public sealed record Success;

/// <summary>
/// Either <see cref="Success"/> or an <see cref="Error"/> (a C# 15 union).
/// A <c>switch</c> over it must handle both cases, so a failure cannot be ignored by accident.
/// </summary>
public union Result(Success, Error);

/// <summary>
/// Either a value of <typeparamref name="T"/> or an <see cref="Error"/>.
/// </summary>
public union Result<T>(T, Error) where T : notnull;
