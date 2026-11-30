using EcommerceApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Client;

namespace EcommerceApi.Infrastructure.Services.BackgroundServices;

public class TokenCleanupService(IServiceScopeFactory scopeFactory, ILogger<TokenCleanupService> logger)
  : BackgroundService
{
  // IServiceScopeFactory => Singleton Itself.
  private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
  private readonly TimeSpan _interval = TimeSpan.FromHours(24);


  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    logger.LogInformation("Token Cleanup Service started");
    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

    while (!stoppingToken.IsCancellationRequested)
    {
      try
      {
        await CLeanupExpiredTokensAsync(stoppingToken);
      }
      catch (Exception ex)
      {
        logger.LogError(ex, "Error during token cleanup");
      }

      await Task.Delay(_interval, stoppingToken);
    }
  }


  private async Task CLeanupExpiredTokensAsync(CancellationToken stoppingToken)
  {
    using var scope = _scopeFactory.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var expiredDate = DateTime.UtcNow;
    var expiredTokens = await dbContext.Users
      .Where(u => u.PasswordResetToken != null && u.PasswordResetTokenExpiry < expiredDate)
      .ToListAsync(stoppingToken);

    if (expiredTokens.Count == 0)
    {
      logger.LogInformation("No ExpiredTokens Found");
      return;
    }

    foreach (var user in expiredTokens)
    {
      user.PasswordResetToken = null;
      user.PasswordResetTokenExpiry = null;
    }

    await dbContext.SaveChangesAsync(stoppingToken);
    logger.LogInformation("Cleaned up {Count} expired tokens", expiredTokens.Count);
  }
}


