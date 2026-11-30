using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Products;
using EcommerceApi.Application.Helpers;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Infrastructure.Services;

public class ProductService(IUnitOfWork unitOfWork, ICacheService cacheService) : IProductService
{
    public async Task<PagedResult<ProductListDto>> GetProductsAsync(ProductQueryParams queryParams,
        CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.Products.QueryNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        // Apply filters
        // filter by category
        if (queryParams.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == queryParams.CategoryId.Value);

        // filter by product name or description
        if (!string.IsNullOrWhiteSpace(queryParams.Search))
            query = query.Where(p => p.Name.Contains(queryParams.Search) || p.Description.Contains(queryParams.Search));

        // filter by InStock only
        if (queryParams.InStock.HasValue)
            query = query.Where(p => p.InStock == queryParams.InStock.Value);

        // filter by price [Min-Max]
        if (queryParams.MinPrice.HasValue)
            query = query.Where(p => p.Price >= queryParams.MinPrice.Value);

        if (queryParams.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= queryParams.MaxPrice.Value);

        // Apply sorting
        query = queryParams.SortBy?.ToLower() switch
        {
            "price" => queryParams.SortOrder?.ToLower() == "desc"
                ? query.OrderByDescending(p => p.Price)
                : query.OrderBy(p => p.Price),
            "rating" => queryParams.SortOrder?.ToLower() == "desc"
                ? query.OrderByDescending(p => p.Rating)
                : query.OrderBy(p => p.Rating),
            "name" => queryParams.SortOrder?.ToLower() == "desc"
                ? query.OrderByDescending(p => p.Name)
                : query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        return await PaginationHelper.CreateAsync<Product, ProductListDto>(
            query, queryParams.PageNumber, queryParams.PageSize, cancellationToken);
    }

    public async Task<ProductDto?> GetProductByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Products
            .QueryNoTracking()
            .Where(p => p.Id == id)
            .ProjectToType<ProductDto>()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<ProductListDto>> GetFlashSalesAsync(int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"products_flash_{pageNumber}_{pageSize}";
        return await cacheService.GetOrSetAsync(cacheKey, async () =>
        {
            var query = unitOfWork.Products.QueryNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsFlashSale)
                .OrderByDescending(p => p.Discount);

            return await PaginationHelper.CreateAsync<Product, ProductListDto>(
                query, pageNumber, pageSize, cancellationToken);
        }, TimeSpan.FromMinutes(10));
    }

    public async Task<PagedResult<ProductListDto>> GetBestSellingAsync(int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"products_best_{pageNumber}_{pageSize}";
        return await cacheService.GetOrSetAsync(cacheKey, async () =>
        {
            var query = unitOfWork.Products.QueryNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsBestSelling)
                .OrderByDescending(p => p.SalesCount);

            return await PaginationHelper.CreateAsync<Product, ProductListDto>(
                query, pageNumber, pageSize, cancellationToken);
        }, TimeSpan.FromMinutes(10));
    }

    public async Task<PagedResult<ProductListDto>> GetNewArrivalsAsync(int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        string cacheKey = $"products_new_{pageNumber}_{pageSize}";
        return await cacheService.GetOrSetAsync(cacheKey, async () =>
        {
            var query = unitOfWork.Products.QueryNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsNew)
                .OrderByDescending(p => p.CreatedAt);

            return await PaginationHelper.CreateAsync<Product, ProductListDto>(
                query, pageNumber, pageSize, cancellationToken);
        }, TimeSpan.FromMinutes(10));
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = request.Adapt<Product>();

        if (request.Images is { Count: > 0 })
        {
            var order = 0;
            foreach (var url in request.Images)
            {
                product.Images.Add(new ProductImage
                {
                    ImageUrl = url,
                    DisplayOrder = order++
                });
            }
        }

        if (request.Colors is { Count: > 0 })
        {
            product.Colors = request.Colors.Adapt<List<ProductColor>>();
        }

        await unitOfWork.Products.AddAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        // memory object, not from the DB. wanna the DB object return GetByIdAsync(id);
        return product.Adapt<ProductDto>();
    }


    public async Task<ProductDto?> UpdateProductAsync(int id, UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await unitOfWork.Products.Query()
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
            return null;

        request.Adapt(product);

        // Remove images that the client wants to delete
        if (request.ImagesToDelete is { Count: > 0 })
        {
            var imagesToRemove = product.Images
                .Where(i => request.ImagesToDelete.Contains(i.ImageUrl))
                .ToList();

            foreach (var image in imagesToRemove)
                product.Images.Remove(image);
        }

        // Add new images
        if (request.Images is { Count: > 0 })
        {
            var currentMaxOrder = product.Images is { Count: > 0 }
                ? product.Images.Max(i => i.DisplayOrder)
                : -1;

            foreach (var url in request.Images)
            {
                product.Images.Add(new ProductImage
                {
                    ImageUrl = url,
                    DisplayOrder = ++currentMaxOrder
                });
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return product.Adapt<ProductDto>();
    }

    public async Task<bool> DeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        var affectedRows = await unitOfWork.Products.Query()
            .Where(p => p.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
        return affectedRows > 0;
    }
}
