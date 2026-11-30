namespace EcommerceApi.Application.Configuration;

/// <summary>
/// Google OAuth authentication settings.
/// Bind to "GoogleAuth" section in appsettings.json
/// </summary>
public class GoogleAuthSettings
{
    public string ClientId { get; set; } = string.Empty;
}
