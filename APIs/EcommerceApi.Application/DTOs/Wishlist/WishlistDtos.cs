namespace EcommerceApi.Application.DTOs.Wishlist;

public record WishlistDto(
    List<WishlistItemDto> Items,
    int TotalItems
);

public record WishlistItemDto(
    int Id,
    int ProductId,
    string ProductName,
    string ProductImageUrl,
    decimal Price,
    int Discount,
    decimal DiscountedPrice,
    int Rating,
    bool InStock
);
