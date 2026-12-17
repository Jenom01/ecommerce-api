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
    /// Longest possible key: five fields of at most MaxFieldLength plus four separators.
    /// </summary>
    public const int MaxKeyLength = 5 * MaxFieldLength + 4;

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
    /// The address in a normalized form: each field trimmed, repeated spaces collapsed and upper-cased,
    /// then joined. Two addresses of one user with the same key are the same address. It is stored so the
    /// database can refuse duplicates with a unique index.
    /// </summary>
    public string NormalizedKey { get; private set; } = default!;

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
        NormalizedKey = BuildKey(FirstName, LastName, Street, City, Country);
    }

    public void MakeDefault() => IsDefault = true;

    public void ClearDefault() => IsDefault = false;

    /// <summary>
    /// Builds the duplicate-detection key. Public and static so AuthService can compare a request with the
    /// saved addresses using exactly the rule the entity uses.
    /// </summary>
    public static string BuildKey(string firstName, string lastName, string street, string city, string country)
        => string.Join('\u001F', new[] { firstName, lastName, street, city, country }.Select(Normalize));

    // Splitting on whitespace drops the ends and collapses runs of spaces in one step.
    private static string Normalize(string value)
        => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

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
