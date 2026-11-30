using EcommerceApi.Domain.Entities;

namespace EcommerceApi.Application.DTOs.Orders;

public record OrderDto(
    int Id,
    string ShippingAddress1,
    string? ShippingAddress2,
    string City,
    string ZipCode,
    string Country,
    string Phone,
    OrderStatus Status,
    decimal TotalPrice,
    DateTime DateOrdered,
    List<OrderItemDto> OrderItems
);

public record OrderItemDto(
    int Id,
    int ProductId,
    string ProductName,
    string ProductImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record CreateOrderRequest(
    string ShippingAddress1,
    string? ShippingAddress2,
    string City,
    string ZipCode,
    string Country,
    string Phone
);

public record OrderItemRequest(
    int ProductId,
    int Quantity
);
