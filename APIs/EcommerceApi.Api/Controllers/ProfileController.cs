using System.Security.Claims;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Profile;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Interfaces; // Added for IUnitOfWork
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;
    private readonly IPhotoService _photoService;
    private readonly IUnitOfWork _unitOfWork; // Needed to save photo URL to User

    public ProfileController(
        IProfileService profileService, 
        IPhotoService photoService,
        IUnitOfWork unitOfWork)
    {
        _profileService = profileService;
        _photoService = photoService;
        _unitOfWork = unitOfWork;
    }

    // ... [GetProfile and UpdateProfile remain the same] ...

    [HttpPost("photo")]
    public async Task<ActionResult<ApiResponse<string>>> UploadPhoto([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<string>.ErrorResponse("Unauthorized"));

        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<string>.ErrorResponse("No file uploaded"));

        var photoUrl = await _photoService.AddPhotoAsync(file);

        // Update User entity with new photo URL
        var user = await _unitOfWork.Users.GetByIdAsync(userId.Value, cancellationToken);
        if (user == null)
             return NotFound(ApiResponse<string>.ErrorResponse("User not found"));

        user.PhotoUrl = photoUrl;
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<string>.SuccessResponse(photoUrl, "Photo uploaded successfully"));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> GetProfile(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<ProfileDto>.ErrorResponse("Unauthorized"));

        var profile = await _profileService.GetProfileAsync(userId.Value, cancellationToken);
        if (profile == null)
            return NotFound(ApiResponse<ProfileDto>.ErrorResponse("Profile not found"));

        return Ok(ApiResponse<ProfileDto>.SuccessResponse(profile));
    }

    [HttpPut]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<ProfileDto>.ErrorResponse("Unauthorized"));

        try
        {
            var profile = await _profileService.UpdateProfileAsync(userId.Value, request, cancellationToken);
            return Ok(ApiResponse<ProfileDto>.SuccessResponse(profile, "Profile updated successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ProfileDto>.ErrorResponse(ex.Message));
        }
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
