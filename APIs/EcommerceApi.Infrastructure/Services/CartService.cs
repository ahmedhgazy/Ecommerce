using EcommerceApi.Application.DTOs.Cart;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Infrastructure.Services;

public class CartService(IUnitOfWork unitOfWork) : ICartService
{
    public async Task<CartDto> GetCartAsync(int userId, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.CartItems.QueryNoTracking()
            .Where(c => c.UserId == userId);

        var items = await query
            .Select(c => new CartItemDto(
                c.Id,
                c.ProductId,
                c.Product.Name,
                c.Product.ImageUrl,
                c.Product.Price,
                c.Product.Discount,
                c.Product.Price - (c.Product.Price * c.Product.Discount / 100.0m), // price - discount
                c.Quantity,
                (c.Product.Price - (c.Product.Price * c.Product.Discount / 100.0m)) *
                c.Quantity, // (price - discount) * quantity
                c.Product.InStock,
                c.Product.AvailableQuantity
            ))
            .ToListAsync(cancellationToken);

        if (items.Count == 0)
            return CartDto.Empty();

        return new CartDto(
            items,
            items.Sum(i => i.SubTotal),
            items.Sum(i => i.Quantity)
        );
    }

    public async Task<CartDto> AddToCartAsync(int userId, AddToCartRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validate quantity
        if (request.Quantity <= 0)
            throw new InvalidOperationException("Quantity must be greater than zero");

        // Verify user exists (safeguard for orphan tokens in dev)
        if (!await unitOfWork.Users.AnyAsync(u => u.Id == userId, cancellationToken))
        {
            // Throwing UnauthorizedAccessException usually results in 401/403 which forces logout on client
            throw new UnauthorizedAccessException("User not found in database. Please login again.");
        }

        // Check if product exists
        var product = await unitOfWork.Products.GetByIdAsync(request.ProductId, cancellationToken) ??
                      throw new InvalidOperationException("Product not found");

        // Check if item already in cart
        var existingItem = await unitOfWork.CartItems.FirstOrDefaultAsync(
            c => c.UserId == userId && c.ProductId == request.ProductId,
            cancellationToken);

        if (existingItem != null)
        {
            existingItem.Quantity += request.Quantity;
        }
        else
        {
            var cartItem = new CartItem
            {
                UserId = userId,
                ProductId = request.ProductId,
                Quantity = request.Quantity
            };
            await unitOfWork.CartItems.AddAsync(cartItem, cancellationToken);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (Helpers.DbExceptionHelper.IsUniqueConstraintViolation(ex))
        {
            // Race condition: another request inserted the same item
            // Reload and update quantity instead
            var raceItem = await unitOfWork.CartItems.FirstOrDefaultAsync(
                c => c.UserId == userId && c.ProductId == request.ProductId,
                cancellationToken);
            if (raceItem != null)
            {
                raceItem.Quantity += request.Quantity;
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return await GetCartAsync(userId, cancellationToken);
    }


    public async Task<CartDto> UpdateCartItemAsync(int userId, int productId, UpdateCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var cartItem = await unitOfWork.CartItems.FirstOrDefaultAsync(
            c => c.UserId == userId && c.ProductId == productId,
            cancellationToken) ?? throw new InvalidOperationException("Cart item not found");
        if (request.Quantity <= 0)
        {
            unitOfWork.CartItems.Remove(cartItem);
        }
        else
        {
            cartItem.Quantity = request.Quantity;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetCartAsync(userId, cancellationToken);
    }

    public async Task<CartDto> RemoveFromCartAsync(
        int userId,
        int productId,
        CancellationToken cancellationToken = default)
    {
        await unitOfWork.CartItems.Query()
            .Where(c => c.UserId == userId && c.ProductId == productId)
            .ExecuteDeleteAsync(cancellationToken);

        return await GetCartAsync(userId, cancellationToken);
    }


    public async Task<bool> ClearCartAsync(int userId, CancellationToken cancellationToken = default)
    {
        var affectedRows = await unitOfWork.CartItems.Query()
            .Where(c => c.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        return affectedRows > 0;
    }
}
