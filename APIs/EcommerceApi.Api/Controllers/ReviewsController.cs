using System.Security.Claims;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Reviews;
using EcommerceApi.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Api.Controllers;

[ApiController]
[Route("api")]
public class ReviewsController(IReviewService reviewService) : ControllerBase
{
    private readonly IReviewService _reviewService = reviewService;

    /// <summary>
    /// Get paginated reviews for a product
    /// </summary>
    [HttpGet("products/{productId:int}/reviews")]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> GetProductReviews(
        int productId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var reviews = await _reviewService.GetProductReviewsAsync(productId, page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<ReviewDto>>.SuccessResponse(reviews));
    }

    /// <summary>
    /// Get review summary (average rating and distribution)
    /// </summary>
    [HttpGet("products/{productId:int}/reviews/summary")]
    public async Task<ActionResult<ApiResponse<ReviewSummaryDto>>> GetReviewSummary(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var summary = await _reviewService.GetReviewSummaryAsync(productId, cancellationToken);
        return Ok(ApiResponse<ReviewSummaryDto>.SuccessResponse(summary));
    }

    /// <summary>
    /// Get current user's review for a product
    /// </summary>
    [Authorize]
    [HttpGet("products/{productId:int}/reviews/my-review")]
    public async Task<ActionResult<ApiResponse<ReviewDto?>>> GetMyReview(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<ReviewDto>.ErrorResponse("Unauthorized"));

        var review = await _reviewService.GetUserReviewForProductAsync(userId.Value, productId, cancellationToken);
        return Ok(ApiResponse<ReviewDto?>.SuccessResponse(review));
    }

    /// <summary>
    /// Check if current user can review the product
    /// </summary>
    [Authorize]
    [HttpGet("products/{productId:int}/reviews/can-review")]
    public async Task<ActionResult<ApiResponse<bool>>> CanReview(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<bool>.ErrorResponse("Unauthorized"));

        var canReview = await _reviewService.CanUserReviewProductAsync(userId.Value, productId, cancellationToken);
        return Ok(ApiResponse<bool>.SuccessResponse(canReview));
    }

    /// <summary>
    /// Create a new review for a product
    /// </summary>
    [Authorize]
    [HttpPost("products/{productId:int}/reviews")]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> CreateReview(
        int productId,
        [FromBody] CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<ReviewDto>.ErrorResponse("Unauthorized"));

        try
        {
            var review = await _reviewService.CreateReviewAsync(userId.Value, productId, request, cancellationToken);
            return CreatedAtAction(
                nameof(GetProductReviews),
                new { productId },
                ApiResponse<ReviewDto>.SuccessResponse(review, "Review created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ReviewDto>.ErrorResponse(ex.Message));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<ReviewDto>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Update an existing review
    /// </summary>
    [Authorize]
    [HttpPut("reviews/{reviewId:int}")]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> UpdateReview(
        int reviewId,
        [FromBody] UpdateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<ReviewDto>.ErrorResponse("Unauthorized"));

        try
        {
            var review = await _reviewService.UpdateReviewAsync(userId.Value, reviewId, request, cancellationToken);
            if (review == null)
                return NotFound(ApiResponse<ReviewDto>.ErrorResponse("Review not found"));

            return Ok(ApiResponse<ReviewDto>.SuccessResponse(review, "Review updated successfully"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<ReviewDto>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Delete a review
    /// </summary>
    [Authorize]
    [HttpDelete("reviews/{reviewId:int}")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteReview(
        int reviewId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<bool>.ErrorResponse("Unauthorized"));

        try
        {
            var deleted = await _reviewService.DeleteReviewAsync(userId.Value, reviewId, cancellationToken);
            if (!deleted)
                return NotFound(ApiResponse<bool>.ErrorResponse("Review not found"));

            return Ok(ApiResponse<bool>.SuccessResponse(true, "Review deleted successfully"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
