using EcommerceApi.Domain.Common;

namespace EcommerceApi.Domain.Entities;

public class UserProfile : BaseEntity
{
    public int UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Address { get; set; }
    public string? ZipCode { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }

    // Navigation Property
    public User User { get; set; } = null!;
}
