namespace E_Commerce.Domain.Identity;

/// <summary>
/// One of a customer's saved delivery addresses. A user owns many; at most one is the default.
/// It is not a <c>BaseEntity</c>: that class brings soft delete and audit fields wired to the catalog
/// context, and an address is personal data that should be really deleted with its user.
/// Like <c>Product</c>, its state changes only through methods that validate.
/// </summary>
public sealed class UserAddress
{
    public const int MaxFieldLength = 50;

    /// <summary>
    /// The most addresses one user may keep. Enforced by AuthService, which owns the rule.
    /// </summary>
    public const int MaxPerUser = 10;

    public Guid Id { get; private set; }

    /// <summary>
    /// The owner. Only the id is stored here, so Domain does not depend on the Identity types.
    /// </summary>
    public Guid UserId { get; private set; }

    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public string Street { get; private set; } = default!;
    public string City { get; private set; } = default!;
    public string Country { get; private set; } = default!;

    /// <summary>
    /// True for the address checkout pre-selects. A user has at most one.
    /// </summary>
    public bool IsDefault { get; private set; }

    /// <summary>
    /// Used to pick the newest address when the default is deleted.
    /// </summary>
    public DateTimeOffset CreatedAt { get; private set; }

    // Needed by EF Core to create instances when reading from the database.
    private UserAddress() { }

    /// <summary>
    /// The only public way to create an address, so validation always runs.
    /// </summary>
    public static UserAddress Create(Guid userId, string firstName, string lastName,
        string street, string city, string country, DateTimeOffset createdAt, bool isDefault)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.", nameof(userId));

        var address = new UserAddress { UserId = userId, CreatedAt = createdAt, IsDefault = isDefault };
        address.Update(firstName, lastName, street, city, country);
        return address;
    }

    /// <summary>
    /// Replaces every text field. The address is saved as a whole, never field by field.
    /// </summary>
    public void Update(string firstName, string lastName, string street, string city, string country)
    {
        FirstName = Clean(firstName, nameof(firstName));
        LastName = Clean(lastName, nameof(lastName));
        Street = Clean(street, nameof(street));
        City = Clean(city, nameof(city));
        Country = Clean(country, nameof(country));
    }

    public void MakeDefault() => IsDefault = true;

    public void ClearDefault() => IsDefault = false;

    private static string Clean(string value, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        value = value.Trim();

        if (value.Length > MaxFieldLength)
            throw new ArgumentException(
                $"{name} cannot exceed {MaxFieldLength} characters.", name);

        return value;
    }
}
