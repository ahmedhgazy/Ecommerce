namespace EcommerceApi.Domain.Common;

public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    
    /// <summary>
    /// Concurrency token for optimistic locking. 
    /// EF Core automatically checks this value on updates.
    /// </summary>
    public byte[]? RowVersion { get; set; }
}
