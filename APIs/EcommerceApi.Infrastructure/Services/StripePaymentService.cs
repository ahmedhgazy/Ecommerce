using Stripe;
using EcommerceApi.Application.Configuration;
using Microsoft.Extensions.Options;
using System.Text.Json;
using EcommerceApi.Application.DTOs.Payments;

namespace EcommerceApi.Infrastructure.Services;

public interface IPaymentService
{
    Task<PaymentIntent> CreatePaymentIntentAsync(decimal amount, string currency = "usd", string? description = null);
    Task<PaymentIntent> GetPaymentIntentAsync(string paymentIntentId);
    
    /// <summary>
    /// Creates a PaymentIntent with checkout data stored in metadata.
    /// The order will be created by the webhook after payment succeeds.
    /// </summary>
    Task<PaymentIntent> CreateCheckoutSessionAsync(
        int userId,
        CreateCheckoutSessionRequest request,
        CancellationToken cancellationToken = default);
}

public class StripePaymentService : IPaymentService
{
    private readonly StripeSettings _stripeSettings;

    public StripePaymentService(IOptions<StripeSettings> stripeSettings)
    {
        _stripeSettings = stripeSettings.Value;
        
        if (string.IsNullOrEmpty(_stripeSettings.SecretKey))
            throw new ArgumentNullException(nameof(stripeSettings), "Stripe SecretKey is missing");
        
        StripeConfiguration.ApiKey = _stripeSettings.SecretKey;
    }

    public async Task<PaymentIntent> CreatePaymentIntentAsync(decimal amount, string currency = "usd", string? description = null)
    {
        var options = new PaymentIntentCreateOptions
        {
            Amount = (long)(amount * 100), // Convert to cents
            Currency = currency,
            Description = description,
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
            {
                Enabled = true,
            },
        };

        var service = new PaymentIntentService();
        return await service.CreateAsync(options);
    }

    public async Task<PaymentIntent> GetPaymentIntentAsync(string paymentIntentId)
    {
        var service = new PaymentIntentService();
        return await service.GetAsync(paymentIntentId);
    }

    public async Task<PaymentIntent> CreateCheckoutSessionAsync(
        int userId,
        CreateCheckoutSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        // Calculate total amount from items
        var totalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice);

        // Serialize checkout data to store in metadata
        // Stripe metadata values are limited to 500 characters, so we store essential data
        var checkoutData = new
        {
            UserId = userId,
            Items = request.Items.Select(i => new { i.ProductId, i.Quantity, i.UnitPrice }).ToList(),
            Shipping = request.Shipping,
            CustomerEmail = request.CustomerEmail,
            CustomerName = request.CustomerName
        };

        var checkoutJson = JsonSerializer.Serialize(checkoutData);

        var options = new PaymentIntentCreateOptions
        {
            Amount = (long)(totalAmount * 100), // Convert to cents
            Currency = "usd",
            Description = $"Checkout for {request.CustomerName}",
            ReceiptEmail = request.CustomerEmail,
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
            {
                Enabled = true,
            },
            Metadata = new Dictionary<string, string>
            {
                ["checkout_data"] = checkoutJson,
                ["user_id"] = userId.ToString(),
                ["created_at"] = DateTime.UtcNow.ToString("O")
            }
        };

        var service = new PaymentIntentService();
        return await service.CreateAsync(options, cancellationToken: cancellationToken);
    }
}

