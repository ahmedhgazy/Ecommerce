namespace EcommerceApi.Application.DTOs.Profile;

public record ProfileDto(
    int Id,
    int UserId,
    string? FirstName,
    string? LastName,
    string? Address,
    string? ZipCode,
    string? PhoneNumber,
    DateTime? DateOfBirth,
    string? City,
    string? Country,
    string Email
);

public record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    string? Address,
    string? ZipCode,
    string? PhoneNumber,
    DateTime? DateOfBirth,
    string? City,
    string? Country
);
