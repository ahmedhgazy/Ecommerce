using EcommerceApi.Application.DTOs.Admin;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Api.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    // Dashboard Stats
    [HttpGet("dashboard/stats")]
    public async Task<ActionResult<ApiResponse<DashboardStatsDto>>> GetDashboardStats(CancellationToken cancellationToken)
    {
        var stats = await _adminService.GetDashboardStatsAsync(cancellationToken);
        return Ok(ApiResponse<DashboardStatsDto>.SuccessResponse(stats));
    }

    [HttpGet("dashboard/recent-orders")]
    public async Task<ActionResult<ApiResponse<List<RecentOrderDto>>>> GetRecentOrders(
        [FromQuery] int count = 5,
        CancellationToken cancellationToken = default)
    {
        var orders = await _adminService.GetRecentOrdersAsync(count, cancellationToken);
        return Ok(ApiResponse<List<RecentOrderDto>>.SuccessResponse(orders));
    }

    [HttpGet("dashboard/top-products")]
    public async Task<ActionResult<ApiResponse<List<TopProductDto>>>> GetTopProducts(
        [FromQuery] int count = 5,
        CancellationToken cancellationToken = default)
    {
        var products = await _adminService.GetTopProductsAsync(count, cancellationToken);
        return Ok(ApiResponse<List<TopProductDto>>.SuccessResponse(products));
    }

    // Orders Management
    [HttpGet("orders")]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminOrderDto>>>> GetAllOrders(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _adminService.GetAllOrdersAsync(pageNumber, pageSize, status, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminOrderDto>>.SuccessResponse(result));
    }

    [HttpGet("orders/{id:int}")]
    public async Task<ActionResult<ApiResponse<AdminOrderDto>>> GetOrder(int id, CancellationToken cancellationToken)
    {
        var order = await _adminService.GetOrderByIdAsync(id, cancellationToken);
        if (order == null)
            return NotFound(ApiResponse<AdminOrderDto>.ErrorResponse("Order not found"));

        return Ok(ApiResponse<AdminOrderDto>.SuccessResponse(order));
    }

    [HttpPut("orders/{id:int}/status")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateOrderStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.UpdateOrderStatusAsync(id, request.Status, cancellationToken);
        if (!result)
            return NotFound(ApiResponse<bool>.ErrorResponse("Order not found or invalid status"));

        return Ok(ApiResponse<bool>.SuccessResponse(true, "Order status updated successfully"));
    }

    // Users Management
    [HttpGet("users")]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminUserDto>>>> GetAllUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _adminService.GetAllUsersAsync(pageNumber, pageSize, search, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminUserDto>>.SuccessResponse(result));
    }

    [HttpGet("users/{id:int}")]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> GetUser(int id, CancellationToken cancellationToken)
    {
        var user = await _adminService.GetUserByIdAsync(id, cancellationToken);
        if (user == null)
            return NotFound(ApiResponse<AdminUserDto>.ErrorResponse("User not found"));

        return Ok(ApiResponse<AdminUserDto>.SuccessResponse(user));
    }

    [HttpDelete("users/{id:int}")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteUser(int id, CancellationToken cancellationToken)
    {
        var result = await _adminService.DeleteUserAsync(id, cancellationToken);
        if (!result)
            return NotFound(ApiResponse<bool>.ErrorResponse("User not found"));

        return Ok(ApiResponse<bool>.SuccessResponse(true, "User deleted successfully"));
    }
}
