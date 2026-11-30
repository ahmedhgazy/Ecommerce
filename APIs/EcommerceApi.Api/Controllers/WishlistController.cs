using System.Security.Claims;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Wishlist;
using EcommerceApi.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class WishlistController : ControllerBase
{
    private readonly IWishlistService _wishlistService;

    public WishlistController(IWishlistService wishlistService)
    {
        _wishlistService = wishlistService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> GetWishlist(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<WishlistDto>.ErrorResponse("Unauthorized"));

        var wishlist = await _wishlistService.GetWishlistAsync(userId.Value, cancellationToken);
        return Ok(ApiResponse<WishlistDto>.SuccessResponse(wishlist));
    }

    [HttpPost("{productId:int}")]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> AddToWishlist(
        int productId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<WishlistDto>.ErrorResponse("Unauthorized"));

        try
        {
            var wishlist = await _wishlistService.AddToWishlistAsync(userId.Value, productId, cancellationToken);
            return Ok(ApiResponse<WishlistDto>.SuccessResponse(wishlist, "Item added to wishlist"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<WishlistDto>.ErrorResponse(ex.Message));
        }
    }

    [HttpDelete("{productId:int}")]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> RemoveFromWishlist(
        int productId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<WishlistDto>.ErrorResponse("Unauthorized"));

        var wishlist = await _wishlistService.RemoveFromWishlistAsync(userId.Value, productId, cancellationToken);
        return Ok(ApiResponse<WishlistDto>.SuccessResponse(wishlist, "Item removed from wishlist"));
    }

    [HttpGet("{productId:int}/check")]
    public async Task<ActionResult<ApiResponse<bool>>> IsInWishlist(
        int productId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<bool>.ErrorResponse("Unauthorized"));

        var isInWishlist = await _wishlistService.IsInWishlistAsync(userId.Value, productId, cancellationToken);
        return Ok(ApiResponse<bool>.SuccessResponse(isInWishlist));
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
