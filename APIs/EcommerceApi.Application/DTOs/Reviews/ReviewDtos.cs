namespace EcommerceApi.Application.DTOs.Reviews;

// Response DTOs
public record ReviewDto(
    int Id,
    int Rating,
    string? Title,
    string Comment,
    bool IsVerifiedPurchase,
    DateTime CreatedAt,
    ReviewUserDto User
);

public record ReviewUserDto(
    int Id,
    string DisplayName,
    string? PhotoUrl
);

public record ReviewSummaryDto(
    double AverageRating,
    int TotalReviews,
    Dictionary<int, int> RatingDistribution // {5: 100, 4: 50, 3: 20, 2: 10, 1: 5}
);

// Request DTOs
public record CreateReviewRequest(
    int Rating,        // Required: 1-5
    string? Title,     // Optional
    string Comment     // Required
);

public record UpdateReviewRequest(
    int Rating,
    string? Title,
    string Comment
);
