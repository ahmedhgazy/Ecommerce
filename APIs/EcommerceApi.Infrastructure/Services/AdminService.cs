using EcommerceApi.Application.DTOs.Admin;
using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.Helpers;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Infrastructure.Services;

public class AdminService(IUnitOfWork unitOfWork) : IAdminService
{
    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var startOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var startOfPreviousMonth = startOfMonth.AddMonths(-1);

        var stats = await unitOfWork.Orders.QueryNoTracking()
            .GroupBy(o => 1)
            .Select(g => new
            {
                TotalOrders = g.Count(),
                TotalRevenue = g.Sum(o => o.Status != OrderStatus.Cancelled ? o.TotalPrice : 0m),

                CurrentMonthOrders = g.Sum(o => o.DateOrdered >= startOfMonth ? 1 : 0),
                CurrentMonthRevenue = g.Sum(o =>
                    o.DateOrdered >= startOfMonth && o.Status != OrderStatus.Cancelled ? o.TotalPrice : 0m),

                PreviousMonthOrders = g.Sum(o =>
                    o.DateOrdered >= startOfPreviousMonth && o.DateOrdered < startOfMonth ? 1 : 0),
                PreviousMonthRevenue = g.Sum(o =>
                    o.DateOrdered >= startOfPreviousMonth && o.DateOrdered < startOfMonth &&
                    o.Status != OrderStatus.Cancelled
                        ? o.TotalPrice
                        : 0m)
            })
            .FirstOrDefaultAsync(cancellationToken) ?? new
        {
            TotalOrders = 0, TotalRevenue = 0m,
            CurrentMonthOrders = 0, CurrentMonthRevenue = 0m,
            PreviousMonthOrders = 0, PreviousMonthRevenue = 0m
        };

        var totalProducts = await unitOfWork.Products.QueryNoTracking()
            .CountAsync(cancellationToken);

        var totalCustomers = await unitOfWork.Users.QueryNoTracking()
            .Where(u => u.Role != "Admin")
            .CountAsync(cancellationToken);

        var revenueChange = stats.PreviousMonthRevenue > 0
            ? ((stats.CurrentMonthRevenue - stats.PreviousMonthRevenue) / stats.PreviousMonthRevenue) * 100
            : 0;

        var ordersChange = stats.PreviousMonthOrders > 0
            ? ((decimal)(stats.CurrentMonthOrders - stats.PreviousMonthOrders) / stats.PreviousMonthOrders) * 100
            : 0;

        return new DashboardStatsDto(
            TotalRevenue: stats.TotalRevenue,
            TotalOrders: stats.TotalOrders,
            TotalProducts: totalProducts,
            TotalCustomers: totalCustomers,
            RevenueChange: Math.Round(revenueChange, 1),
            OrdersChange: Math.Round(ordersChange, 1),
            ProductsChange: 0,
            CustomersChange: 0
        );
    }

    public async Task<List<RecentOrderDto>> GetRecentOrdersAsync(int count = 5,
        CancellationToken cancellationToken = default)
    {
        var orders = await unitOfWork.Orders.QueryNoTracking()
            .OrderByDescending(o => o.DateOrdered)
            .ProjectToType<RecentOrderDto>()
            .Take(count)
            .ToListAsync(cancellationToken);
        return orders;
    }

    public async Task<List<TopProductDto>> GetTopProductsAsync(int count = 5,
        CancellationToken cancellationToken = default)
    {
        var products = await unitOfWork.Products.QueryNoTracking()
            .OrderByDescending(p => p.SalesCount)
            .ProjectToType<TopProductDto>()
            .Take(count)
            .ToListAsync(cancellationToken);

        return products;
    }


    public async Task<PagedResult<AdminOrderDto>> GetAllOrdersAsync(int pageNumber, int pageSize, string? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.Orders.QueryNoTracking()
            .AsQueryable();

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<OrderStatus>(status, true, out var orderStatus))
        {
            query = query.Where(o => o.Status == orderStatus);
        }

        return await PaginationHelper.CreateAsync<Order, AdminOrderDto>(
            query.OrderByDescending(o => o.DateOrdered), pageNumber, pageSize, cancellationToken);
    }


    public async Task<AdminOrderDto?> GetOrderByIdAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Orders.QueryNoTracking()
            .Where(o => o.Id == orderId)
            .ProjectToType<AdminOrderDto>()
            .FirstOrDefaultAsync(cancellationToken);
        return order;
    }

    public async Task<bool> UpdateOrderStatusAsync(int orderId, string status,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<OrderStatus>(status, true, out var orderStatus))
            return false;

        var affectedRows = await unitOfWork.Orders.Query()
            .Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.Status, orderStatus)
                    .SetProperty(o => o.UpdatedAt, DateTime.UtcNow),
                cancellationToken);
        return affectedRows > 0;
    }

    public async Task<PagedResult<AdminUserDto>> GetAllUsersAsync(int pageNumber, int pageSize, string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.Users.QueryNoTracking()
            .Where(u => u.Role != "Admin")
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(u =>
                u.Email.Contains(search) ||
                (u.DisplayName != null && u.DisplayName.Contains(search)) ||
                (u.FirstName != null && u.FirstName.Contains(search)) ||
                (u.LastName != null && u.LastName.Contains(search)));
        }

        return await PaginationHelper.CreateAsync<User, AdminUserDto>(
            query.OrderByDescending(u => u.CreatedAt), pageNumber, pageSize, cancellationToken);
    }

    public async Task<AdminUserDto?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Users.QueryNoTracking()
            .Where(u => u.Id == userId)
            .ProjectToType<AdminUserDto>()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> DeleteUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var affectedRows = await unitOfWork.Users.Query()
            .Where(u => u.Id == userId)
            .ExecuteDeleteAsync(cancellationToken);
        return affectedRows > 0;
    }
}
