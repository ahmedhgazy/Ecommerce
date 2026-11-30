namespace EcommerceApi.Application.Configuration;

/// <summary>
/// Cloudinary account settings for image upload service.
/// Bind to "Cloudinary" section in appsettings.json
/// </summary>
public class CloudinarySettings
{
    public string CloudName { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
}
