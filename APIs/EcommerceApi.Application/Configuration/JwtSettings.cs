namespace EcommerceApi.Application.Configuration;

/// <summary>
/// JWT authentication settings.
/// Bind to "JwtSettings" section in appsettings.json
/// </summary>
public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;
    public int RefreshTokenExpiryDays { get; set; } = 7;
}
