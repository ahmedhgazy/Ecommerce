using EcommerceApi.Application.DTOs.Wishlist;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Infrastructure.Services;

public class WishlistService(IUnitOfWork unitOfWork) : IWishlistService
{
    public async Task<WishlistDto> GetWishlistAsync(int userId, CancellationToken cancellationToken = default)
    {
        var items = await unitOfWork.WishlistItems.QueryNoTracking()
            .Where(w => w.UserId == userId)
            .ProjectToType<WishlistItemDto>()
            .ToListAsync(cancellationToken);

        return new WishlistDto(items, items.Count);
    }

    public async Task<WishlistDto> AddToWishlistAsync(int userId, int productId,
        CancellationToken cancellationToken = default)
    {
        // Check if product exists
        var productExists = await unitOfWork.Products.AnyAsync(p => p.Id == productId, cancellationToken);
        if (!productExists)
            throw new InvalidOperationException("Product not found");

        // Check if already in wishlist
        var exists = await IsInWishlistAsync(userId, productId, cancellationToken);

        if (!exists)
        {
            var wishlistItem = new WishlistItem
            {
                UserId = userId,
                ProductId = productId
            };
            await unitOfWork.WishlistItems.AddAsync(wishlistItem, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (Helpers.DbExceptionHelper.IsUniqueConstraintViolation(ex))
            {
                // Race condition: another request inserted the same item
                // Silently succeed - the item is now in the wishlist
            }
        }

        return await GetWishlistAsync(userId, cancellationToken);
    }

    public async Task<WishlistDto> RemoveFromWishlistAsync(int userId, int productId,
        CancellationToken cancellationToken = default)
    {
        await unitOfWork.WishlistItems.Query()
            .Where(w => w.UserId == userId && w.ProductId == productId)
            .ExecuteDeleteAsync(cancellationToken);
        return await GetWishlistAsync(userId, cancellationToken);
    }

    public async Task<bool> IsInWishlistAsync(int userId, int productId, CancellationToken cancellationToken = default)
    {
        return await unitOfWork.WishlistItems.AnyAsync(
            w => w.UserId == userId && w.ProductId == productId,
            cancellationToken);
    }
}
