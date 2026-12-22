using E_Commerce.Domain.Identity;

namespace E_Commerce.Domain.Orders;

/// <summary>
/// The delivery address <b>as it was when the order was placed</b>. It is a copy, not a link to
/// <see cref="UserAddress"/>: the customer may edit or delete that address later, and the order must still show
/// where it was really sent. A record, because it is a value (two addresses with the same text are the same address)
/// and has no identity of its own; it is stored in columns of the Orders table.
/// </summary>
public sealed record OrderAddress(string FirstName, string LastName, string Street, string City, string Country)
{
    /// <summary>Copies the text of a saved address into an order address.</summary>
    public static OrderAddress From(UserAddress address)
        => new(address.FirstName, address.LastName, address.Street, address.City, address.Country);
}
