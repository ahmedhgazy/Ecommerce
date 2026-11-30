using EcommerceApi.Application.DTOs.Wishlist;

namespace EcommerceApi.Application.Interfaces;

public interface IWishlistService
{
    Task<WishlistDto> GetWishlistAsync(int userId, CancellationToken cancellationToken = default);
    Task<WishlistDto> AddToWishlistAsync(int userId, int productId, CancellationToken cancellationToken = default);
    Task<WishlistDto> RemoveFromWishlistAsync(int userId, int productId, CancellationToken cancellationToken = default);
    Task<bool> IsInWishlistAsync(int userId, int productId, CancellationToken cancellationToken = default);
}
