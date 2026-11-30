using EcommerceApi.Application.DTOs.Orders;
using EcommerceApi.Domain.Entities;

namespace EcommerceApi.Application.Interfaces;

public interface IOrderService
{
    Task<List<OrderDto>> GetUserOrdersAsync(int userId, CancellationToken cancellationToken = default);
    Task<OrderDto?> GetOrderByIdAsync(int userId, int orderId, CancellationToken cancellationToken = default);
    Task<OrderDto> CreateOrderAsync(int userId, CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto?> UpdateOrderStatusAsync(int orderId, int status, CancellationToken cancellationToken = default);
    
    // Payment tracking
    Task UpdatePaymentIntentIdAsync(int orderId, string paymentIntentId, CancellationToken cancellationToken = default);
    Task UpdatePaymentStatusAsync(string paymentIntentId, PaymentStatus status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an order from webhook payment data (Payment-First flow).
    /// Uses PaymentIntentId as idempotency key to prevent duplicate orders.
    /// </summary>
    Task<OrderDto?> CreateOrderFromPaymentAsync(
        string paymentIntentId,
        int userId,
        List<OrderItemRequest> items,
        CreateOrderRequest shippingDetails,
        CancellationToken cancellationToken = default);
}
