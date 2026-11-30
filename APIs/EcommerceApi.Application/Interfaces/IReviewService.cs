using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Reviews;

namespace EcommerceApi.Application.Interfaces;

public interface IReviewService
{
    /// <summary>
    /// Get paginated reviews for a product
    /// </summary>
    Task<PagedResult<ReviewDto>> GetProductReviewsAsync(
        int productId, 
        int page = 1, 
        int pageSize = 10, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get a specific review by ID
    /// </summary>
    Task<ReviewDto?> GetReviewByIdAsync(int reviewId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the current user's review for a specific product
    /// </summary>
    Task<ReviewDto?> GetUserReviewForProductAsync(
        int userId, 
        int productId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Create a new review (one per user per product)
    /// </summary>
    Task<ReviewDto> CreateReviewAsync(
        int userId, 
        int productId, 
        CreateReviewRequest request, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update an existing review (only by owner)
    /// </summary>
    Task<ReviewDto?> UpdateReviewAsync(
        int userId, 
        int reviewId, 
        UpdateReviewRequest request, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a review (only by owner)
    /// </summary>
    Task<bool> DeleteReviewAsync(
        int userId, 
        int reviewId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get rating summary for a product (average, distribution)
    /// </summary>
    Task<ReviewSummaryDto> GetReviewSummaryAsync(
        int productId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if user can review (hasn't reviewed yet)
    /// </summary>
    Task<bool> CanUserReviewProductAsync(
        int userId, 
        int productId, 
        CancellationToken cancellationToken = default);
}
