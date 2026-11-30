using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EcommerceApi.Infrastructure.Services;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Application.DTOs.Orders;
using EcommerceApi.Application.DTOs.Payments;
using EcommerceApi.Domain.Entities;
using Stripe;
using System.Security.Claims;
using System.Text.Json;

namespace EcommerceApi.Api.Controllers;
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly IOrderService _orderService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IPaymentService paymentService,
        IOrderService orderService,
        IConfiguration configuration,
        ILogger<PaymentsController> logger)
    {
        _paymentService = paymentService;
        _orderService = orderService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Creates a checkout session with PaymentIntent.
    /// Order is NOT created here - it will be created by webhook after payment succeeds.
    /// </summary>
    [HttpPost("create-checkout-session")]
    [Authorize]
    public async Task<IActionResult> CreateCheckoutSession(
        [FromBody] CreateCheckoutSessionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized(new { message = "User not authenticated" });

            var intent = await _paymentService.CreateCheckoutSessionAsync(
                userId.Value,
                request,
                cancellationToken);

            var totalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice);

            return Ok(new CheckoutSessionResponse(
                intent.ClientSecret,
                intent.Id,
                totalAmount
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create checkout session");
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Legacy endpoint - kept for backward compatibility.
    /// For new flow, use create-checkout-session instead.
    /// </summary>
    [HttpPost("create-payment-intent")]
    public async Task<IActionResult> CreatePaymentIntent([FromBody] CreatePaymentIntentRequest request)
    {
        try
        {
            var intent = await _paymentService.CreatePaymentIntentAsync(
                request.Amount, 
                "usd", 
                request.Description ?? $"Order #{request.OrderId}"
            );

            // Store PaymentIntentId on order if provided (legacy flow)
            if (request.OrderId > 0)
            {
                await _orderService.UpdatePaymentIntentIdAsync(request.OrderId, intent.Id);
            }

            return Ok(new { 
                clientSecret = intent.ClientSecret,
                paymentIntentId = intent.Id 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create payment intent for order {OrderId}", request.OrderId);
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Stripe webhook handler.
    /// Creates order from checkout metadata when payment succeeds.
    /// </summary>
    [HttpPost("webhook")]
    public async Task<IActionResult> StripeWebhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        try
        {
            var stripeEvent = EventUtility.ParseEvent(json);

            if (stripeEvent.Type == EventTypes.PaymentIntentSucceeded)
            {
                var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
                if (paymentIntent != null)
                {
                    _logger.LogInformation("Payment Succeeded: {Id}", paymentIntent.Id);
                    
                    // Check if this is the new checkout flow (has checkout_data in metadata)
                    if (paymentIntent.Metadata.TryGetValue("checkout_data", out var checkoutDataJson))
                    {
                        await HandleCheckoutPaymentSuccess(paymentIntent.Id, checkoutDataJson);
                    }
                    else
                    {
                        // Legacy flow: just update payment status
                        await _orderService.UpdatePaymentStatusAsync(
                            paymentIntent.Id, 
                            PaymentStatus.Paid
                        );
                    }
                }
            }
            else if (stripeEvent.Type == EventTypes.PaymentIntentPaymentFailed)
            {
                var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
                if (paymentIntent != null)
                {
                    _logger.LogWarning("Payment Failed: {Id}", paymentIntent.Id);
                    
                    await _orderService.UpdatePaymentStatusAsync(
                        paymentIntent.Id, 
                        PaymentStatus.Failed
                    );
                }
            }

            return Ok();
        }
        catch (StripeException e)
        {
            _logger.LogError(e, "Stripe Webhook Error");
            return BadRequest();
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unexpected error in webhook");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// Handles successful checkout payment by creating the order from metadata.
    /// </summary>
    private async Task HandleCheckoutPaymentSuccess(string paymentIntentId, string checkoutDataJson)
    {
        try
        {
            var checkoutData = JsonSerializer.Deserialize<CheckoutMetadata>(
                checkoutDataJson, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );

            if (checkoutData == null)
            {
                _logger.LogError("Failed to deserialize checkout data for PaymentIntent: {Id}", paymentIntentId);
                return;
            }

            // Convert to OrderService request format
            var orderItems = checkoutData.Items.Select(i => new OrderItemRequest(
                i.ProductId,
                i.Quantity
            )).ToList();

            var shippingDetails = new CreateOrderRequest(
                checkoutData.Shipping.Address1,
                checkoutData.Shipping.Address2,
                checkoutData.Shipping.City,
                checkoutData.Shipping.ZipCode,
                checkoutData.Shipping.Country,
                checkoutData.Shipping.Phone
            );

            // Create order with idempotency (PaymentIntentId is the key)
            await _orderService.CreateOrderFromPaymentAsync(
                paymentIntentId,
                checkoutData.UserId,
                orderItems,
                shippingDetails
            );

            _logger.LogInformation("Order created successfully for PaymentIntent: {Id}, User: {UserId}", 
                paymentIntentId, checkoutData.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create order from checkout data for PaymentIntent: {Id}", paymentIntentId);
            throw; // Re-throw to mark webhook as failed so Stripe retries
        }
    }

    [HttpPost("confirm-payment")]
    public async Task<IActionResult> ConfirmPayment([FromBody] ConfirmPaymentRequest request)
    {
        try
        {
            var intent = await _paymentService.GetPaymentIntentAsync(request.PaymentIntentId);

            if (intent.Status == "succeeded")
            {
                // check if this is the new checkout flow (has checkout_data in metadata)
                if (intent.Metadata.TryGetValue("checkout_data", out var checkoutDataJson))
                {
                    // Manually trigger order creation from metadata
                    // This handles cases where webhook fails or is delayed (e.g. localhost)
                    await HandleCheckoutPaymentSuccess(intent.Id, checkoutDataJson);
                }
                else
                {
                    // Legacy flow: just update payment status
                    await _orderService.UpdatePaymentStatusAsync(intent.Id, PaymentStatus.Paid);
                }
                
                return Ok(new { message = "Payment confirmed and order updated" });
            }

            return BadRequest(new { message = "Payment not successful" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to confirm payment {PaymentIntentId}", request.PaymentIntentId);
            return BadRequest(new { message = ex.Message });
        }
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}

// DTOs for this controller
public class ConfirmPaymentRequest
{
    public string PaymentIntentId { get; set; } = string.Empty;
}

public class CreatePaymentIntentRequest
{
    public decimal Amount { get; set; }
    public int OrderId { get; set; }
    public string? Description { get; set; }
}

// Internal DTO for deserializing checkout metadata from Stripe
internal class CheckoutMetadata
{
    public int UserId { get; set; }
    public List<CheckoutMetadataItem> Items { get; set; } = new();
    public CheckoutMetadataShipping Shipping { get; set; } = null!;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
}

internal class CheckoutMetadataItem
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

internal class CheckoutMetadataShipping
{
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}


