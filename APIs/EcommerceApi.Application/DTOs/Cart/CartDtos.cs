namespace EcommerceApi.Application.DTOs.Cart;

public record CartDto(
    List<CartItemDto> Items,
    decimal TotalPrice,
    int TotalItems
)
{
    public static CartDto Empty() =>
        new CartDto(new(), 0, 0);
};

public record CartItemDto(
    int Id,
    int ProductId,
    string ProductName,
    string ProductImageUrl,
    decimal Price,
    int Discount,
    decimal DiscountedPrice,
    int Quantity,
    decimal SubTotal,
    bool InStock,
    int AvailableQuantity
);

public record AddToCartRequest(
    int ProductId,
    int Quantity = 1
);

public record UpdateCartItemRequest(
    int Quantity
);
