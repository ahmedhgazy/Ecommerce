using EcommerceApi.Domain.Common;

namespace EcommerceApi.Domain.Entities;

public class ProductColor : BaseEntity
{
    public string ColorName { get; set; } = string.Empty;
    public string ColorCode { get; set; } = string.Empty; // Hex color code

    // Foreign Key
    public int ProductId { get; set; }

    // Navigation Property
    public Product Product { get; set; } = null!;
}
