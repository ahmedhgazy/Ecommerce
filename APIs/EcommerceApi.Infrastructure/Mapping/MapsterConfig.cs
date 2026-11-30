using EcommerceApi.Application.DTOs.Admin;
using EcommerceApi.Application.DTOs.Cart;
using EcommerceApi.Application.DTOs.Orders;
using EcommerceApi.Application.DTOs.Products;
using EcommerceApi.Application.DTOs.Wishlist;
using EcommerceApi.Domain.Entities;
using Mapster;

namespace EcommerceApi.Infrastructure.Mapping;

/// <summary>
/// Centralized Mapster configuration for all entity-to-DTO mappings.
/// Call Configure() once at application startup.
/// </summary>
public static class MapsterConfig
{
    public static void Configure()
    {
        // ============================================
        // Product Mappings
        // ============================================

        // Product -> ProductListDto
        TypeAdapterConfig<Product, ProductListDto>.NewConfig()
            .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : string.Empty);

        // Product -> ProductDto (detailed)
        TypeAdapterConfig<Product, ProductDto>.NewConfig()
            .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : string.Empty)
            .Map(dest => dest.DiscountedPrice, src => src.Price - (src.Price * src.Discount / 100))
            .Map(dest => dest.Images, src => src.Images.OrderBy(i => i.DisplayOrder).Select(i => i.ImageUrl).ToList())
            .Map(dest => dest.Colors, src => src.Colors.Adapt<List<ProductColorDto>>());

        // CreateProductRequest -> Product
        TypeAdapterConfig<CreateProductRequest, Product>.NewConfig()
            .Ignore(dest => dest.Images)
            .Ignore(dest => dest.Colors);

        // UpdateProductRequest -> Product
        TypeAdapterConfig<UpdateProductRequest, Product>.NewConfig()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Images)
            .Ignore(dest => dest.Colors);
        // .IgnoreNullValues(true)

        // ProductColor -> ProductColorDto
        TypeAdapterConfig<ProductColor, ProductColorDto>.NewConfig();

        // ============================================
        // Category Mappings
        // ============================================

        TypeAdapterConfig<Category, CategoryDto>.NewConfig()
            .Map(dest => dest.ProductCount, src => src.Products != null ? src.Products.Count : 0);

        // ============================================
        // Order Mappings
        // ============================================

        // Order -> OrderDto (user-facing)
        TypeAdapterConfig<Order, OrderDto>.NewConfig()
            .Map(dest => dest.OrderItems, src => src.OrderItems.Adapt<List<OrderItemDto>>());

        // OrderItem -> OrderItemDto
        TypeAdapterConfig<OrderItem, OrderItemDto>.NewConfig()
            .Map(dest => dest.ProductName, src => src.Product != null ? src.Product.Name : string.Empty)
            .Map(dest => dest.ProductImageUrl, src => src.Product != null ? src.Product.ImageUrl : string.Empty);

        // Order -> AdminOrderDto
        TypeAdapterConfig<Order, AdminOrderDto>.NewConfig()
            .Map(dest => dest.CustomerName, src => src.User != null
                ? (src.User.DisplayName ?? $"{src.User.FirstName} {src.User.LastName}".Trim())
                : string.Empty)
            .Map(dest => dest.CustomerEmail, src => src.User != null ? src.User.Email : string.Empty)
            .Map(dest => dest.ShippingAddress, src => $"{src.ShippingAddress1} {src.ShippingAddress2}".Trim())
            .Map(dest => dest.Status, src => src.Status.ToString())
            .Map(dest => dest.Items, src => src.OrderItems.Adapt<List<AdminOrderItemDto>>());

        // OrderItem -> AdminOrderItemDto
        TypeAdapterConfig<OrderItem, AdminOrderItemDto>.NewConfig()
            .Map(dest => dest.ProductName, src => src.Product != null ? src.Product.Name : string.Empty)
            .Map(dest => dest.ProductImage, src => src.Product != null ? src.Product.ImageUrl : string.Empty);

        // ============================================
        // Admin Mappings
        // ============================================

        // Order -> RecentOrderDto
        TypeAdapterConfig<Order, RecentOrderDto>.NewConfig()
            .Map(dest => dest.CustomerName, src => src.User != null
                ? (src.User.DisplayName ?? $"{src.User.FirstName} {src.User.LastName}".Trim())
                : string.Empty)
            .Map(dest => dest.CustomerEmail, src => src.User != null ? src.User.Email : string.Empty)
            .Map(dest => dest.ProductName, src => src.OrderItems.FirstOrDefault() != null
                ? src.OrderItems.First().Product.Name
                : "Multiple Items")
            .Map(dest => dest.Amount, src => src.TotalPrice)
            .Map(dest => dest.Status, src => src.Status.ToString());

        // User -> AdminUserDto
        TypeAdapterConfig<User, AdminUserDto>.NewConfig()
            .Map(dest => dest.OrderCount, src => src.Orders != null ? src.Orders.Count : 0)
            .Map(dest => dest.TotalSpent, src => src.Orders != null
                ? src.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalPrice)
                : 0);

        // Product -> TopProductDto
        TypeAdapterConfig<Product, TopProductDto>.NewConfig()
            .Map(dest => dest.Revenue, src => src.SalesCount * (src.Price - (src.Price * src.Discount / 100)));

        // ============================================
        // Cart Mappings
        // ============================================

        TypeAdapterConfig<CartItem, CartItemDto>.NewConfig()
            .Map(dest => dest.ProductName, src => src.Product.Name)
            .Map(dest => dest.ProductImageUrl, src => src.Product.ImageUrl)
            .Map(dest => dest.Price, src => src.Product.Price)
            .Map(dest => dest.Discount, src => src.Product.Discount)
            .Map(dest => dest.DiscountedPrice,
                src => src.Product.Price - (src.Product.Price * src.Product.Discount / 100))
            .Map(dest => dest.SubTotal,
                src => (src.Product.Price - (src.Product.Price * src.Product.Discount / 100)) * src.Quantity)
            .Map(dest => dest.InStock, src => src.Product.InStock)
            .Map(dest => dest.AvailableQuantity, src => src.Product.AvailableQuantity);

        // ============================================
        // Wishlist Mappings
        // ============================================

        TypeAdapterConfig<WishlistItem, WishlistItemDto>.NewConfig()
            .Map(dest => dest.ProductName, src => src.Product.Name)
            .Map(dest => dest.ProductImageUrl, src => src.Product.ImageUrl)
            .Map(dest => dest.Price, src => src.Product.Price)
            .Map(dest => dest.Discount, src => src.Product.Discount)
            .Map(dest => dest.DiscountedPrice,
                src => src.Product.Price - (src.Product.Price * src.Product.Discount / 100))
            .Map(dest => dest.Rating, src => src.Product.Rating)
            .Map(dest => dest.InStock, src => src.Product.InStock);
    }
}
