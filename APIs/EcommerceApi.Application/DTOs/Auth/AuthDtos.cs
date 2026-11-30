namespace EcommerceApi.Application.DTOs.Auth;

public record RegisterRequest(
    string Email,
    string Password,
    string? FirstName,
    string? LastName
);

public record LoginRequest(
    string Email,
    string Password
);

public record GoogleLoginRequest(
    string IdToken
);

public record RefreshTokenRequest(
    string? RefreshToken
);

public record ForgotPasswordRequest(
    string Email
);

public record ResetPasswordRequest(
    string Email,
    string Token,
    string NewPassword
);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword
);

public record AuthResponse(
    int UserId,
    string Email,
    string? DisplayName,
    string? FirstName,
    string? LastName,
    string? PhotoUrl,
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt
);

public record UserDto(
    int Id,
    string Email,
    string? DisplayName,
    string? FirstName,
    string? LastName,
    string? PhotoUrl,
    bool EmailVerified
);
