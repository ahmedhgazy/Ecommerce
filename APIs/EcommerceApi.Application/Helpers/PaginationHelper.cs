using EcommerceApi.Application.DTOs.Common;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Application.Helpers;

/// <summary>
/// Helper class to create paginated results with automatic mapping.
/// Eliminates repeated pagination boilerplate across services.
/// </summary>
public static class PaginationHelper
{
    /// <summary>
    /// Creates a paginated result with automatic Mapster projection.
    /// </summary>
    /// <typeparam name="TEntity">Source entity type</typeparam>
    /// <typeparam name="TDto">Destination DTO type</typeparam>
    /// <param name="query">The queryable source (must be ordered before calling)</param>
    /// <param name="pageNumber">Page number (1-based)</param>
    /// <param name="pageSize">Number of items per page</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated result with mapped DTOs</returns>
    public static async Task<PagedResult<TDto>> CreateAsync<TEntity, TDto>(
        IQueryable<TEntity> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
        where TEntity : class
        where TDto : class
    {
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ProjectToType<TDto>() // mapping via Mapster
            // ProjectToType do the work of .Include() and .Select() // gets the wanted columnt that we want to project to the dto "only wanted column exists in the DTO"
            .ToListAsync(cancellationToken);

        return new PagedResult<TDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// Creates a paginated result without mapping (when items are already DTOs or need custom mapping).
    /// </summary>
    public static async Task<PagedResult<T>> CreateWithoutMappingAsync<T>(
        IQueryable<T> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
        where T : class
    {
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
