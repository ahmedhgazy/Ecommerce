using EcommerceApi.Domain.Common;

namespace EcommerceApi.Domain.Entities;

public class Review : BaseEntity
{
    public int Rating { get; set; } // 1-5 stars
    public string? Title { get; set; }
    public string Comment { get; set; } = string.Empty;
    public bool IsVerifiedPurchase { get; set; }

    // Foreign Keys
    public int ProductId { get; set; }
    public int UserId { get; set; }

    // Navigation Properties
    public Product Product { get; set; } = null!;
    public User User { get; set; } = null!;
}
