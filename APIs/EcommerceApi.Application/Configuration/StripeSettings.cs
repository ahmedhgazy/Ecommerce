namespace EcommerceApi.Application.Configuration;

/// <summary>
/// Stripe payment gateway settings.
/// Bind to "StripeSettings" section in appsettings.json
/// </summary>
public class StripeSettings
{
    public string PublishableKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}
