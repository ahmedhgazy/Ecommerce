using EcommerceApi.Domain.Common;

namespace EcommerceApi.Domain.Entities;

public class ProductImage : BaseEntity
{
    public string ImageUrl { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    // Foreign Key
    public int ProductId { get; set; }

    // Navigation Property
    public Product Product { get; set; } = null!;
}
