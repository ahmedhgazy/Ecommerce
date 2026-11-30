using EcommerceApi.Application.Interfaces;
using EcommerceApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EcommerceApi.Infrastructure.Services.BackgroundServices;

public class LowStockMonitorService(IServiceScopeFactory scopeFactory, ILogger<LowStockMonitorService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {

            await CheckLowStockAsync(stoppingToken);

            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
        }
    }

    private async Task CheckLowStockAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var lowStockThreshold = 5;
        // there is should be a a LowStockAlert property in Product entity, but for simplicity, I I'll just check AvailableQuantity directly here.
        // "&& !p.LowStockAlertSent"
        var lowStockProducts = await dbContext.Products
            .Where(p => p.AvailableQuantity <= lowStockThreshold)
            .ToListAsync(stoppingToken);

        foreach (var product in lowStockProducts)
        {
            await notificationService.NotifyAsync(
               title: $"Low Stock Alert: {product.Name}",
                message: $"Only {product.AvailableQuantity} units remaining",
                type: "warning",
                relatedEntityId: product.Id.ToString(),
                relatedEntityType: "Product"
            );
            logger.LogWarning("Low stock alert for product {ProductId}: {Stock} remaining",
          product.Id, product.AvailableQuantity);
        }

        if (lowStockProducts.Count > 0)
        {
            await dbContext.SaveChangesAsync(stoppingToken);
        }
    }

}