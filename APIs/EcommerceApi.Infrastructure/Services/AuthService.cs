using EcommerceApi.Application.Configuration;
using EcommerceApi.Application.DTOs.Auth;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace EcommerceApi.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly GoogleAuthSettings _googleAuthSettings;
    private readonly IEmailService _emailService;
    private readonly INotificationService _notificationService;

    public AuthService(
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings,
        IOptions<GoogleAuthSettings> googleAuthSettings,
        IEmailService emailService,
        INotificationService notificationService)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _googleAuthSettings = googleAuthSettings.Value;
        _emailService = emailService;
        _notificationService = notificationService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        // Check if user exists
        var existingUser =
            await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (existingUser != null)
            throw new InvalidOperationException("User with this email already exists");

        // Create new user
        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            DisplayName = $"{request.FirstName} {request.LastName}".Trim(),
            EmailVerified = false
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Notify Admin of new user
        await _notificationService.NotifyAsync(
            "New User Registered",
            $"{user.DisplayName} ({user.Email}) joined the platform.",
            "info",
            user.Id.ToString(),
            "User"
        );

        // Generate tokens
        return await GenerateAuthResponse(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (user == null)
            throw new InvalidOperationException("Invalid email or password");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new InvalidOperationException("Invalid email or password");

        return await GenerateAuthResponse(user, cancellationToken);
    }

    public async Task<AuthResponse> GoogleLoginAsync(GoogleLoginRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_googleAuthSettings.ClientId))
            throw new InvalidOperationException("Google ClientId not configured");

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { _googleAuthSettings.ClientId }
                });
        }
        catch (Exception)
        {
            throw new InvalidOperationException("Invalid Google token");
        }

        // Check if user exists by Google ID or email
        var user = await _unitOfWork.Users.FirstOrDefaultAsync(
            u => u.GoogleId == payload.Subject || u.Email == payload.Email,
            cancellationToken);

        if (user == null)
        {
            // Create new user from Google account
            user = new User
            {
                Email = payload.Email,
                GoogleId = payload.Subject,
                DisplayName = payload.Name,
                FirstName = payload.GivenName,
                LastName = payload.FamilyName,
                PhotoUrl = payload.Picture,
                EmailVerified = payload.EmailVerified,
                PasswordHash = string.Empty // No password for Google users
            };

            await _unitOfWork.Users.AddAsync(user, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else if (string.IsNullOrEmpty(user.GoogleId))
        {
            // Link existing account with Google
            user.GoogleId = payload.Subject;
            user.PhotoUrl = payload.Picture;
            user.EmailVerified = true;
            _unitOfWork.Users.Update(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await GenerateAuthResponse(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new InvalidOperationException("Invalid or expired refresh token");

        var user = await _unitOfWork.Users.FirstOrDefaultAsync(
            u => u.RefreshToken == request.RefreshToken && u.RefreshTokenExpiryTime > DateTime.UtcNow,
            cancellationToken);

        if (user == null)
            throw new InvalidOperationException("Invalid or expired refresh token");

        return await GenerateAuthResponse(user, cancellationToken);
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (user == null)
            return true; // Don't reveal if user exists

        // Generate password reset token
        var resetToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        user.PasswordResetToken = BCrypt.Net.BCrypt.HashPassword(resetToken);
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Send email
        await _emailService.SendPasswordResetEmailAsync(user.Email, resetToken, cancellationToken);

        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (user == null)
            throw new InvalidOperationException("Invalid reset request");

        // Verify reset token
        if (string.IsNullOrEmpty(user.PasswordResetToken) ||
            user.PasswordResetTokenExpiry == null ||
            user.PasswordResetTokenExpiry < DateTime.UtcNow)
        {
            throw new InvalidOperationException("Reset token is invalid or expired");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Token, user.PasswordResetToken))
        {
            throw new InvalidOperationException("Invalid reset token");
        }

        // Update password and clear reset token
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ChangePasswordAsync(int userId, ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken)
                   ?? throw new InvalidOperationException("User not found");

        if (string.IsNullOrEmpty(user.PasswordHash))
            throw new InvalidOperationException("User does not have a password set (use reset flow)");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new InvalidOperationException("Current password is incorrect");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> LogoutAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            return false;

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<UserDto?> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
        if (user == null)
            return null;

        return new UserDto(
            user.Id,
            user.Email,
            user.DisplayName,
            user.FirstName,
            user.LastName,
            user.PhotoUrl,
            user.EmailVerified
        );
    }

    private async Task<AuthResponse> GenerateAuthResponse(User user, CancellationToken cancellationToken)
    {
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        var refreshTokenExpiryDays = _jwtSettings.RefreshTokenExpiryDays;

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(refreshTokenExpiryDays);
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var expirationMinutes = _jwtSettings.ExpirationMinutes;

        return new AuthResponse(
            user.Id,
            user.Email,
            user.DisplayName,
            user.FirstName,
            user.LastName,
            user.PhotoUrl,
            accessToken,
            refreshToken,
            DateTime.UtcNow.AddMinutes(expirationMinutes)
        );
    }
}
