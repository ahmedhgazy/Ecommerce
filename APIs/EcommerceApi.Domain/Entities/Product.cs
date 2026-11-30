using EcommerceApi.Domain.Common;

namespace EcommerceApi.Domain.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Rating { get; set; }
    public int ReviewCount { get; set; }
    public bool InStock { get; set; } = true;
    public int AvailableQuantity { get; set; }
    public int Discount { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsNew { get; set; }
    public int SalesCount { get; set; }
    public bool IsFlashSale { get; set; }
    public bool IsBestSelling { get; set; }

    // Foreign Key
    public int CategoryId { get; set; }

    // Navigation Properties
    public Category Category { get; set; } = null!;
    public ICollection<ProductImage> Images { get; set; } = [];
    public ICollection<ProductColor> Colors { get; set; } = [];
    public ICollection<OrderItem> OrderItems { get; set; } = [];
    public ICollection<WishlistItem> WishlistItems { get; set; } = [];
    public ICollection<CartItem> CartItems { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
}
