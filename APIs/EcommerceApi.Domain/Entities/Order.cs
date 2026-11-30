using EcommerceApi.Domain.Common;

namespace EcommerceApi.Domain.Entities;

public class Order : BaseEntity
{
    public int UserId { get; set; }
    public string ShippingAddress1 { get; set; } = string.Empty;
    public string? ShippingAddress2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal TotalPrice { get; set; }
    public DateTime DateOrdered { get; set; } = DateTime.UtcNow;
    
    // Payment tracking
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
    public string? StripePaymentIntentId { get; set; }

    // Navigation Properties
    public User User { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public enum OrderStatus
{
    Pending = 0,
    Processing = 1,
    Shipped = 2,
    Delivered = 3,
    Cancelled = 4
}

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Failed = 2,
    Refunded = 3
}

