namespace E_Commerce.Domain.Baskets;

/// <summary>
/// Says whose basket is meant: a guest's (the id the client made up) or a logged-in user's.
/// The kind is part of the stored key, so a guest who sends a user's id gets an empty guest basket
/// and never reaches that user's basket. Created only through <see cref="ForGuest"/> and <see cref="ForUser"/>.
/// </summary>
public sealed record BasketKey
{
    private BasketKey(Guid id, bool isUser)
    {
        Id = id;
        IsUser = isUser;
    }

    public Guid Id { get; }
    public bool IsUser { get; }

    public string Value => IsUser ? $"user:{Id:N}" : Id.ToString("N");

    public static BasketKey ForGuest(Guid basketId) => new(basketId, isUser: false);
    public static BasketKey ForUser(Guid userId) => new(userId, isUser: true);
}
