namespace EcommerceApi.Application.DTOs.Products;

using Common;

public record ProductDto(
    int Id,
    string Name,
    string Description,
    decimal Price,
    int Rating,
    int ReviewCount,
    bool InStock,
    int AvailableQuantity,
    int Discount,
    string ImageUrl,
    bool IsNew,
    int SalesCount,
    bool IsFlashSale,
    bool IsBestSelling,
    int CategoryId,
    string CategoryName,
    decimal DiscountedPrice,
    List<string> Images,
    List<ProductColorDto> Colors
);

public record ProductColorDto(
    int Id,
    string ColorName,
    string ColorCode
);

public record ProductListDto(
    int Id,
    string Name,
    decimal Price,
    int Rating,
    int ReviewCount,
    bool InStock,
    int Discount,
    string ImageUrl,
    bool IsNew,
    int CategoryId,
    string CategoryName,
    int AvailableQuantity
);

public record CreateProductRequest(
    string Name,
    string Description,
    decimal Price,
    int Rating,
    bool InStock,
    int AvailableQuantity,
    int Discount,
    string ImageUrl,
    bool IsNew,
    bool IsFlashSale,
    bool IsBestSelling,
    int CategoryId,
    List<string>? Images,
    List<CreateProductColorRequest>? Colors
);

public record CreateProductColorRequest(
    string ColorName,
    string ColorCode
);

public record UpdateProductRequest(
    string Name,
    string Description,
    decimal Price,
    int Rating,
    bool InStock,
    int AvailableQuantity,
    int Discount,
    string ImageUrl,
    bool IsNew,
    bool IsFlashSale,
    bool IsBestSelling,
    int CategoryId,
    List<string>? Images,
    List<string>? ImagesToDelete
);

public class ProductQueryParams : PaginationParams
{
    public ProductQueryParams()
    {
        PageSize = 8;
    }

    public int? CategoryId { get; set; }
    public string? Search { get; set; }
    public string? SortBy { get; set; } // name, price, rating
    public string? SortOrder { get; set; } = "asc"; // asc, desc
    public bool? InStock { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
}
