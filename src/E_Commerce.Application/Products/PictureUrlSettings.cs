namespace E_Commerce.Application.Products;

/// <summary>
/// The Cloudinary base URL. The database stores only the file name; the projection adds this prefix.
/// Changing the host needs a config change, not a data migration.
/// </summary>
internal sealed record PictureUrlSettings(string BaseUrl);
