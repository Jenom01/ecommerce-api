namespace E_Commerce.Application.Common
{
    public sealed record class Ok;

    public union Result(Ok, Error);

    public union Result<T>(T, Error) where T : notnull;
}
