namespace EcommerceApi.Application.Configuration;

/// <summary>
/// General application settings.
/// Bind to "App" section in appsettings.json
/// </summary>
public class AppSettings
{
    public string FrontendUrl { get; set; } = "http://localhost:4200";
}
