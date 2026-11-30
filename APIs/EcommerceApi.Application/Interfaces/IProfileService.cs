using EcommerceApi.Application.DTOs.Profile;

namespace EcommerceApi.Application.Interfaces;

public interface IProfileService
{
    Task<ProfileDto?> GetProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<ProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}
