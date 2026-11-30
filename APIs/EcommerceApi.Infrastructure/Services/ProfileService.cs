using EcommerceApi.Application.DTOs.Profile;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Mapster;

namespace EcommerceApi.Infrastructure.Services;

public class ProfileService(IUnitOfWork unitOfWork) : IProfileService
{
    public async Task<ProfileDto?> GetProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Users.QueryNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new ProfileDto(
                u.Profile != null ? u.Profile.Id : 0,
                u.Id, // UserId
                u.Profile.FirstName ?? u.FirstName,
                u.Profile.LastName ?? u.LastName,
                u.Profile.Address,
                u.Profile.ZipCode,
                u.Profile.PhoneNumber,
                u.Profile.DateOfBirth,
                u.Profile.City,
                u.Profile.Country,
                u.Email
            ))
            .FirstOrDefaultAsync(cancellationToken);
    }


    public async Task<ProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await unitOfWork.Users.Query()
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
            throw new InvalidOperationException("User not found");

        if (!string.IsNullOrEmpty(request.FirstName)) user.FirstName = request.FirstName;
        if (!string.IsNullOrEmpty(request.LastName)) user.LastName = request.LastName;
        if (user.Profile == null)
        {
            user.Profile = new UserProfile
            {
                UserId = userId
            };
            request.Adapt(user.Profile);
        }
        else
        {
            request.Adapt(user.Profile);
        }
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (Helpers.DbExceptionHelper.IsUniqueConstraintViolation(ex))
        {
            throw new InvalidOperationException("Profile was updated by another request, please try again.");
        }

        return new ProfileDto(
            user.Profile.Id,
            user.Id,
            user.Profile.FirstName,
            user.Profile.LastName,
            user.Profile.Address,
            user.Profile.ZipCode,
            user.Profile.PhoneNumber,
            user.Profile.DateOfBirth,
            user.Profile.City,
            user.Profile.Country,
            user.Email
        );
    }
}

   

