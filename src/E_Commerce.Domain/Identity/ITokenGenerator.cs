namespace E_Commerce.Domain.Identity;

/// <summary>
/// Creates the access token for a user. A port, so Application does not know about JWT libraries.
/// </summary>
public interface ITokenGenerator
{
    AccessToken Create(UserAccount user);
}
