namespace E_Commerce.Infrastructure.Data.Seed
{
    public interface IDataSeeder
    {
        Task SeedAsync(CancellationToken ct = default);
    }
}
