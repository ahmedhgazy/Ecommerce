using System;

namespace EcommerceApi.Domain.Entities
{
    public class Notification
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = "info"; // success, warning, error, info
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? RelatedEntityId { get; set; } // Optional: ID of order/product
        public string? RelatedEntityType { get; set; } // Optional: "Order", "Product"
    }
}
