using EcommerceApi.Application.DTOs.Orders;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Infrastructure.Services;

public class OrderService(IUnitOfWork unitOfWork, INotificationService notificationService)
    : IOrderService
{
    public async Task<List<OrderDto>> GetUserOrdersAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Orders.QueryNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.DateOrdered)
            .ProjectToType<OrderDto>()
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int userId, int orderId,
        CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Orders.QueryNoTracking()
            .Where(o => o.Id == orderId && o.UserId == userId)
            .ProjectToType<OrderDto>()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<OrderDto> CreateOrderAsync(int userId, CreateOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        // Get cart items
        var cartItems = await unitOfWork.CartItems.Query()
            .Include(c => c.Product)
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);

        if (!cartItems.Any())
            throw new InvalidOperationException("Cart is empty");

        // Begin transaction for atomic operation
        await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // Validate stock availability BEFORE creating order
            foreach (var cartItem in cartItems)
            {
                if (cartItem.Quantity <= 0)
                    throw new InvalidOperationException($"Invalid quantity for product {cartItem.Product.Name}");

                if (cartItem.Product.AvailableQuantity < cartItem.Quantity)
                    throw new InvalidOperationException(
                        $"Insufficient stock for {cartItem.Product.Name}. Available: {cartItem.Product.AvailableQuantity}, Requested: {cartItem.Quantity}");
            }

            // Calculate total price
            var totalPrice = cartItems.Sum(c =>
                (c.Product.Price - (c.Product.Price * c.Product.Discount / 100)) * c.Quantity);

            // Create order
            var order = new Order
            {
                UserId = userId,
                ShippingAddress1 = request.ShippingAddress1,
                ShippingAddress2 = request.ShippingAddress2,
                City = request.City,
                ZipCode = request.ZipCode,
                Country = request.Country,
                Phone = request.Phone,
                Status = OrderStatus.Pending,
                TotalPrice = totalPrice,
                DateOrdered = DateTime.UtcNow
            };

            await unitOfWork.Orders.AddAsync(order, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Create order items and update stock (entities are already tracked)
            foreach (var cartItem in cartItems)
            {
                var orderItem = new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = cartItem.ProductId,
                    Quantity = cartItem.Quantity,
                    UnitPrice = cartItem.Product.Price - (cartItem.Product.Price * cartItem.Product.Discount / 100),
                    TotalPrice = (cartItem.Product.Price - (cartItem.Product.Price * cartItem.Product.Discount / 100)) *
                                 cartItem.Quantity
                };
                await unitOfWork.OrderItems.AddAsync(orderItem, cancellationToken);

                // Update product stock (product is already tracked from the Include)
                cartItem.Product.AvailableQuantity -= cartItem.Quantity;
                cartItem.Product.SalesCount += cartItem.Quantity;
                if (cartItem.Product.AvailableQuantity <= 0)
                    cartItem.Product.InStock = false;

                // Low Stock Warning
                if (cartItem.Product.AvailableQuantity < 5)
                {
                    await notificationService.NotifyAsync(
                        "Low Stock Warning",
                        $"Product '{cartItem.Product.Name}' is low on stock ({cartItem.Product.AvailableQuantity} remaining).",
                        "warning",
                        cartItem.ProductId.ToString(),
                        "Product"
                    );
                }
            }

            //  Cart items are NOT removed here - they are cleared after successful payment
            // This allows users to retry payment if it fails without losing their cart

            // Single save for order items and stock updates
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Commit transaction
            await unitOfWork.CommitAsync(cancellationToken);

            // Fetch user for notification
            var user = await unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
            var userName = user?.DisplayName ?? user?.Email ?? $"User {userId}";

            // Notify Admin
            await notificationService.NotifyAsync(
                "New Order Received",
                $"Order #{order.Id} placed by {userName}",
                "success",
                order.Id.ToString(),
                "Order"
            );

            return (await GetOrderByIdAsync(userId, order.Id, cancellationToken))!;
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<OrderDto?> UpdateOrderStatusAsync(int orderId, int status,
        CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Orders.Query()
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order == null)
            return null;

        order.Status = (OrderStatus)status;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return order.Adapt<OrderDto>();
    }

    public async Task UpdatePaymentIntentIdAsync(int orderId, string paymentIntentId,
        CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Orders.GetByIdAsync(orderId, cancellationToken);
        if (order != null)
        {
            order.StripePaymentIntentId = paymentIntentId;
            // _unitOfWork.Orders.Update(order); // No need to call Update since the entity is tracked
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task UpdatePaymentStatusAsync(string paymentIntentId, PaymentStatus status,
        CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Orders.Query()
            .FirstOrDefaultAsync(o => o.StripePaymentIntentId == paymentIntentId, cancellationToken);

        if (order != null)
        {
            order.PaymentStatus = status;

            // If payment succeeded, also update order status to Processing and clear cart
            if (status == PaymentStatus.Paid)
            {
                order.Status = OrderStatus.Processing;

                // Clear user's cart after successful payment
                var cartItems = await unitOfWork.CartItems.Query()
                    .Where(c => c.UserId == order.UserId)
                    .ToListAsync(cancellationToken);

                if (cartItems.Count > 0)
                {
                    unitOfWork.CartItems.RemoveRange(cartItems);
                }
            }

            // _unitOfWork.Orders.Update(order); // No need to call Update since the entity is tracked
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Creates an order from webhook payment data.
    /// Uses PaymentIntentId as idempotency key to prevent duplicate orders.
    /// </summary>
    public async Task<OrderDto?> CreateOrderFromPaymentAsync(
        string paymentIntentId,
        int userId,
        List<OrderItemRequest> items,
        CreateOrderRequest shippingDetails,
        CancellationToken cancellationToken = default)
    {
        // IDEMPOTENCY CHECK: If an order with this PaymentIntentId already exists, return it
        var existingOrder = await unitOfWork.Orders.Query()
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.StripePaymentIntentId == paymentIntentId, cancellationToken);

        if (existingOrder != null)
        {
            // Order already created for this payment - return existing (idempotent response)
            return existingOrder.Adapt<OrderDto>();
        }

        // Begin transaction for atomic operation
        await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // Calculate total price from items
            decimal totalPrice = 0;
            var orderItems = new List<OrderItem>();

            foreach (var item in items)
            {
                var product = await unitOfWork.Products.GetByIdAsync(item.ProductId, cancellationToken);
                if (product == null)
                    throw new InvalidOperationException($"Product {item.ProductId} not found");

                // Validate stock availability
                if (product.AvailableQuantity < item.Quantity)
                    throw new InvalidOperationException(
                        $"Insufficient stock for {product.Name}. Available: {product.AvailableQuantity}, Requested: {item.Quantity}");

                var unitPrice = product.Price - (product.Price * product.Discount / 100);
                var itemTotalPrice = unitPrice * item.Quantity;
                totalPrice += itemTotalPrice;

                orderItems.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = itemTotalPrice
                });

                // Update product stock
                product.AvailableQuantity -= item.Quantity;
                product.SalesCount += item.Quantity;
                if (product.AvailableQuantity <= 0)
                    product.InStock = false;

                unitOfWork.Products.Update(product);

                // Low Stock Warning
                if (product.AvailableQuantity < 5)
                {
                    await notificationService.NotifyAsync(
                        "Low Stock Warning",
                        $"Product '{product.Name}' is low on stock ({product.AvailableQuantity} remaining).",
                        "warning",
                        product.Id.ToString(),
                        "Product"
                    );
                }
            }

            // Create order with PAID status (called after successful payment)
            var order = new Order
            {
                UserId = userId,
                ShippingAddress1 = shippingDetails.ShippingAddress1,
                ShippingAddress2 = shippingDetails.ShippingAddress2,
                City = shippingDetails.City,
                ZipCode = shippingDetails.ZipCode,
                Country = shippingDetails.Country,
                Phone = shippingDetails.Phone,
                Status = OrderStatus.Processing, // Already processing since payment succeeded
                PaymentStatus = PaymentStatus.Paid,
                StripePaymentIntentId = paymentIntentId, // CRITICAL: This is the idempotency key
                TotalPrice = totalPrice,
                DateOrdered = DateTime.UtcNow
            };

            await unitOfWork.Orders.AddAsync(order, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Add order items
            foreach (var orderItem in orderItems)
            {
                orderItem.OrderId = order.Id;
                await unitOfWork.OrderItems.AddAsync(orderItem, cancellationToken);
            }

            // Clear user's cart
            var cartItems = await unitOfWork.CartItems.Query()
                .Where(c => c.UserId == userId)
                .ToListAsync(cancellationToken);

            if (cartItems.Any())
            {
                unitOfWork.CartItems.RemoveRange(cartItems);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);

            // Fetch user for notification
            var user = await unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
            var userName = user?.DisplayName ?? user?.Email ?? $"User {userId}";

            // Notify Admin
            await notificationService.NotifyAsync(
                "New Order Received (Paid)",
                $"Order #{order.Id} placed by {userName} - Payment confirmed",
                "success",
                order.Id.ToString(),
                "Order"
            );

            // Return the created order
            return (await GetOrderByIdAsync(userId, order.Id, cancellationToken))!;
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

