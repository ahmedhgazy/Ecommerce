namespace EcommerceApi.Application.DTOs.Admin;

public record DashboardStatsDto(
    decimal TotalRevenue,
    int TotalOrders,
    int TotalProducts,
    int TotalCustomers,
    decimal RevenueChange,
    decimal OrdersChange,
    decimal ProductsChange,
    decimal CustomersChange
);

public record RecentOrderDto(
    int Id,
    string CustomerName,
    string CustomerEmail,
    string ProductName,
    decimal Amount,
    string Status,
    DateTime DateOrdered
);

public record TopProductDto(
    int Id,
    string Name,
    string ImageUrl,
    int SalesCount,
    decimal Revenue
);

public record AdminUserDto(
    int Id,
    string Email,
    string? DisplayName,
    string? FirstName,
    string? LastName,
    string? PhotoUrl,
    DateTime CreatedAt,
    int OrderCount,
    decimal TotalSpent
);

public record AdminOrderDto(
    int Id,
    int UserId,
    string CustomerName,
    string CustomerEmail,
    string ShippingAddress,
    string City,
    string Country,
    string Phone,
    string Status,
    decimal TotalPrice,
    DateTime DateOrdered,
    List<AdminOrderItemDto> Items
);

public record AdminOrderItemDto(
    int ProductId,
    string ProductName,
    string ProductImage,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record UpdateOrderStatusRequest(string Status);
