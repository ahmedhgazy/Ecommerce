using System.Security.Claims;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Orders;
using EcommerceApi.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class OrdersController(
    IOrderService orderService,
    IValidator<CreateOrderRequest> createValidator) : ControllerBase
{
    private readonly IOrderService _orderService = orderService;
    private readonly IValidator<CreateOrderRequest> _createValidator = createValidator;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<OrderDto>>>> GetOrders(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<List<OrderDto>>.ErrorResponse("Unauthorized"));

        var orders = await _orderService.GetUserOrdersAsync(userId.Value, cancellationToken);
        return Ok(ApiResponse<List<OrderDto>>.SuccessResponse(orders));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<OrderDto>>> GetOrder(int id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<OrderDto>.ErrorResponse("Unauthorized"));

        var order = await _orderService.GetOrderByIdAsync(userId.Value, id, cancellationToken);
        if (order == null)
            return NotFound(ApiResponse<OrderDto>.ErrorResponse("Order not found"));

        return Ok(ApiResponse<OrderDto>.SuccessResponse(order));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<OrderDto>>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized(ApiResponse<OrderDto>.ErrorResponse("Unauthorized"));

        var validationResult = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
            return BadRequest(ApiResponse<OrderDto>.ErrorResponse("Validation failed", validationResult.Errors.Select(e => e.ErrorMessage).ToList()));

        try
        {
            var order = await _orderService.CreateOrderAsync(userId.Value, request, cancellationToken);
            return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, ApiResponse<OrderDto>.SuccessResponse(order, "Order created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<OrderDto>.ErrorResponse(ex.Message));
        }
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
