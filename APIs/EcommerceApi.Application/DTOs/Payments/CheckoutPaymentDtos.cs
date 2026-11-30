namespace EcommerceApi.Application.DTOs.Payments;

/// <summary>
/// Request to create a checkout payment session.
/// Contains all data needed to create an order after payment succeeds.
/// </summary>
public record CreateCheckoutSessionRequest(
    List<CheckoutItemDto> Items,
    CheckoutShippingDto Shipping,
    string CustomerEmail,
    string CustomerName
);

/// <summary>
/// Item in the checkout session
/// </summary>
public record CheckoutItemDto(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice
);

/// <summary>
/// Shipping details for the checkout session
/// </summary>
public record CheckoutShippingDto(
    string Address1,
    string? Address2,
    string City,
    string ZipCode,
    string Country,
    string Phone
);

/// <summary>
/// Response from creating a checkout session
/// </summary>
public record CheckoutSessionResponse(
    string ClientSecret,
    string PaymentIntentId,
    decimal TotalAmount
);
