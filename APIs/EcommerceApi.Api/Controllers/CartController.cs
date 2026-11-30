using System.Security.Claims;
using EcommerceApi.Application.DTOs.Cart;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<CartDto>>> GetCart(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<CartDto>.ErrorResponse("Unauthorized"));

        var cart = await _cartService.GetCartAsync(userId.Value, cancellationToken);
        return Ok(ApiResponse<CartDto>.SuccessResponse(cart));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<CartDto>>> AddToCart(
        [FromBody] AddToCartRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<CartDto>.ErrorResponse("Unauthorized"));

        try
        {
            var cart = await _cartService.AddToCartAsync(userId.Value, request, cancellationToken);
            return Ok(ApiResponse<CartDto>.SuccessResponse(cart, "Item added to cart"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<CartDto>.ErrorResponse(ex.Message));
        }
    }

    [HttpPut("{productId:int}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> UpdateCartItem(
        int productId,
        [FromBody] UpdateCartItemRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<CartDto>.ErrorResponse("Unauthorized"));

        try
        {
            var cart = await _cartService.UpdateCartItemAsync(userId.Value, productId, request, cancellationToken);
            return Ok(ApiResponse<CartDto>.SuccessResponse(cart, "Cart item updated"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<CartDto>.ErrorResponse(ex.Message));
        }
    }

    [HttpDelete("{productId:int}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> RemoveFromCart(
        int productId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<CartDto>.ErrorResponse("Unauthorized"));

        var cart = await _cartService.RemoveFromCartAsync(userId.Value, productId, cancellationToken);
        return Ok(ApiResponse<CartDto>.SuccessResponse(cart, "Item removed from cart"));
    }

    [HttpDelete]
    public async Task<ActionResult<ApiResponse<bool>>> ClearCart(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<bool>.ErrorResponse("Unauthorized"));

        await _cartService.ClearCartAsync(userId.Value, cancellationToken);
        return Ok(ApiResponse<bool>.SuccessResponse(true, "Cart cleared"));
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
