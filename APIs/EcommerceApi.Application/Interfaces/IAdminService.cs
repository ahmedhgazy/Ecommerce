using EcommerceApi.Application.DTOs.Admin;
using EcommerceApi.Application.DTOs.Common;

namespace EcommerceApi.Application.Interfaces;

public interface IAdminService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
    Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 5, CancellationToken cancellationToken = default);
    Task<List<TopProductDto>> GetTopProductsAsync(int count = 5, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminOrderDto>> GetAllOrdersAsync(int pageNumber, int pageSize, string? status = null, CancellationToken cancellationToken = default);
    Task<AdminOrderDto?> GetOrderByIdAsync(int orderId, CancellationToken cancellationToken = default);
    Task<bool> UpdateOrderStatusAsync(int orderId, string status, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminUserDto>> GetAllUsersAsync(int pageNumber, int pageSize, string? search = null, CancellationToken cancellationToken = default);
    Task<AdminUserDto?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> DeleteUserAsync(int userId, CancellationToken cancellationToken = default);
}
