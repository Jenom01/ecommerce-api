namespace E_Commerce.Infrastructure.Data.Seed;

internal interface IDataSeeder
{
    Task SeedAsync(CancellationToken ct = default);
}
