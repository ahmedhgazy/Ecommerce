using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Reviews;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using EcommerceApi.Infrastructure.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EcommerceApi.Infrastructure.Services;

public class ReviewService(IUnitOfWork unitOfWork, ILogger<ReviewService> logger) : IReviewService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly ILogger<ReviewService> _logger = logger;

    public async Task<PagedResult<ReviewDto>> GetProductReviewsAsync(
        int productId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = _unitOfWork.Reviews.QueryNoTracking()
            .Include(r => r.User)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var reviews = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => MapToDto(r))
            .ToListAsync(cancellationToken);

        return new PagedResult<ReviewDto>
        {
            Items = reviews,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<ReviewDto?> GetReviewByIdAsync(int reviewId, CancellationToken cancellationToken = default)
    {
        var review = await _unitOfWork.Reviews.QueryNoTracking()
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        return review != null ? MapToDto(review) : null;
    }

    public async Task<ReviewDto?> GetUserReviewForProductAsync(
        int userId,
        int productId,
        CancellationToken cancellationToken = default)
    {
        var review = await _unitOfWork.Reviews.QueryNoTracking()
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.UserId == userId && r.ProductId == productId, cancellationToken);

        return review != null ? MapToDto(review) : null;
    }

    public async Task<ReviewDto> CreateReviewAsync(
        int userId,
        int productId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validate rating
        if (request.Rating < 1 || request.Rating > 5)
            throw new ArgumentException("Rating must be between 1 and 5");

        // Check if product exists
        var product = await _unitOfWork.Products.GetByIdAsync(productId, cancellationToken)
            ?? throw new InvalidOperationException("Product not found");

        // Check if user already reviewed this product
        var existingReview = await _unitOfWork.Reviews.AnyAsync(
            r => r.UserId == userId && r.ProductId == productId, cancellationToken);

        if (existingReview)
            throw new InvalidOperationException("You have already reviewed this product");

        // Check if user has purchased this product (for verified badge)
        var hasPurchased = await _unitOfWork.OrderItems.AnyAsync(
            oi => oi.Order.UserId == userId && oi.ProductId == productId && oi.Order.Status == OrderStatus.Delivered,
            cancellationToken);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // Create the review
            var review = new Review
            {
                UserId = userId,
                ProductId = productId,
                Rating = request.Rating,
                Title = request.Title,
                Comment = request.Comment,
                IsVerifiedPurchase = hasPurchased,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Reviews.AddAsync(review, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Recalculate product rating
            await RecalculateProductRatingAsync(productId, cancellationToken);

            await _unitOfWork.CommitAsync(cancellationToken);

            // Fetch full review with user data
            return await GetReviewByIdAsync(review.Id, cancellationToken)
                ?? throw new InvalidOperationException("Failed to create review");
        }
        catch (DbUpdateException ex) when (DbExceptionHelper.IsUniqueConstraintViolation(ex))
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            throw new InvalidOperationException("You have already reviewed this product");
        }
        catch
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ReviewDto?> UpdateReviewAsync(
        int userId,
        int reviewId,
        UpdateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validate rating
        if (request.Rating < 1 || request.Rating > 5)
            throw new ArgumentException("Rating must be between 1 and 5");

        var review = await _unitOfWork.Reviews.FirstOrDefaultAsync(
            r => r.Id == reviewId, cancellationToken);

        if (review == null)
            return null;

        // Check ownership
        if (review.UserId != userId)
            throw new UnauthorizedAccessException("You can only update your own reviews");

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            review.Rating = request.Rating;
            review.Title = request.Title;
            review.Comment = request.Comment;
            review.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Reviews.Update(review);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Recalculate product rating
            await RecalculateProductRatingAsync(review.ProductId, cancellationToken);

            await _unitOfWork.CommitAsync(cancellationToken);

            return await GetReviewByIdAsync(reviewId, cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> DeleteReviewAsync(
        int userId,
        int reviewId,
        CancellationToken cancellationToken = default)
    {
        var review = await _unitOfWork.Reviews.FirstOrDefaultAsync(
            r => r.Id == reviewId, cancellationToken);

        if (review == null)
            return false;

        // Check ownership
        if (review.UserId != userId)
            throw new UnauthorizedAccessException("You can only delete your own reviews");

        var productId = review.ProductId;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            _unitOfWork.Reviews.Remove(review);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Recalculate product rating
            await RecalculateProductRatingAsync(productId, cancellationToken);

            await _unitOfWork.CommitAsync(cancellationToken);

            return true;
        }
        catch
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ReviewSummaryDto> GetReviewSummaryAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var reviews = await _unitOfWork.Reviews.QueryNoTracking()
            .Where(r => r.ProductId == productId)
            .Select(r => r.Rating)
            .ToListAsync(cancellationToken);

        if (reviews.Count == 0)
        {
            return new ReviewSummaryDto(0, 0, new Dictionary<int, int>
            {
                { 5, 0 }, { 4, 0 }, { 3, 0 }, { 2, 0 }, { 1, 0 }
            });
        }

        var averageRating = Math.Round(reviews.Average(), 1);
        var distribution = reviews
            .GroupBy(r => r)
            .ToDictionary(g => g.Key, g => g.Count());

        // Ensure all ratings 1-5 exist in distribution
        for (int i = 1; i <= 5; i++)
        {
            if (!distribution.ContainsKey(i))
                distribution[i] = 0;
        }

        return new ReviewSummaryDto(averageRating, reviews.Count, distribution);
    }

    public async Task<bool> CanUserReviewProductAsync(
        int userId,
        int productId,
        CancellationToken cancellationToken = default)
    {
        return !await _unitOfWork.Reviews.AnyAsync(
            r => r.UserId == userId && r.ProductId == productId, cancellationToken);
    }

    private async Task RecalculateProductRatingAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(productId, cancellationToken);
        if (product == null) return;

        var reviews = await _unitOfWork.Reviews.QueryNoTracking()
            .Where(r => r.ProductId == productId)
            .ToListAsync(cancellationToken);

        if (reviews.Count == 0)
        {
            product.Rating = 0;
            product.ReviewCount = 0;
        }
        else
        {
            product.Rating = (int)Math.Round(reviews.Average(r => r.Rating));
            product.ReviewCount = reviews.Count;
        }

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Recalculated rating for product {ProductId}: {Rating} ({ReviewCount} reviews)",
            productId, product.Rating, product.ReviewCount);
    }

    private static ReviewDto MapToDto(Review review)
    {
        return new ReviewDto(
            review.Id,
            review.Rating,
            review.Title,
            review.Comment,
            review.IsVerifiedPurchase,
            review.CreatedAt,
            new ReviewUserDto(
                review.User.Id,
                review.User.DisplayName ?? $"{review.User.FirstName} {review.User.LastName}".Trim(),
                review.User.PhotoUrl
            )
        );
    }
}
