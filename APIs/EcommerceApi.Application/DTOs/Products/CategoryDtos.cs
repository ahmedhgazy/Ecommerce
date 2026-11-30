namespace EcommerceApi.Application.DTOs.Products;

public record CategoryDto(
    int Id,
    string Name,
    string Slug,
    string? ImageUrl,
    string? Description,
    int ProductCount
);

public record CreateCategoryRequest(
    string Name,
    string Slug,
    string? ImageUrl,
    string? Description
);

public record UpdateCategoryRequest(
    string Name,
    string Slug,
    string? ImageUrl,
    string? Description
);
