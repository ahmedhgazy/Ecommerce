using EcommerceApi.Application.DTOs.Cart;

namespace EcommerceApi.Application.Interfaces;

public interface ICartService
{
    Task<CartDto> GetCartAsync(int userId, CancellationToken cancellationToken = default);
    Task<CartDto> AddToCartAsync(int userId, AddToCartRequest request, CancellationToken cancellationToken = default);
    Task<CartDto> UpdateCartItemAsync(int userId, int productId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartDto> RemoveFromCartAsync(int userId, int productId, CancellationToken cancellationToken = default);
    Task<bool> ClearCartAsync(int userId, CancellationToken cancellationToken = default);
}
