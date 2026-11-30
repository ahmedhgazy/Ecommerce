using EcommerceApi.Application.DTOs.Products;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Domain.Entities;
using EcommerceApi.Domain.Interfaces;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EcommerceApi.Infrastructure.Services;

public class CategoryService(IUnitOfWork unitOfWork, ICacheService cacheService, ILogger<CategoryService> logger)
    : ICategoryService
{
    private const string AllCategoriesCacheKey = "categories_all";

    public async Task<List<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await cacheService.GetOrSetAsync(AllCategoriesCacheKey, async () =>
        {
            return await unitOfWork.Categories.QueryNoTracking()
                .OrderBy(c => c.Name)
                .ProjectToType<CategoryDto>()
                .ToListAsync(cancellationToken);
        }, TimeSpan.FromHours(1));
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Categories.QueryNoTracking()
            .Where(c => c.Id == id)
            .ProjectToType<CategoryDto>()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CategoryDto?> GetCategoryBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Categories.QueryNoTracking()
            .Where(c => c.Slug == slug)
            .ProjectToType<CategoryDto>()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = new Category
        {
            Name = request.Name,
            Slug = request.Slug,
            ImageUrl = request.ImageUrl,
            Description = request.Description
        };

        await unitOfWork.Categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(AllCategoriesCacheKey);
        logger.LogInformation("Cache invalidated for {CacheKey} after creation.", AllCategoriesCacheKey);

        return new CategoryDto(
            category.Id,
            category.Name,
            category.Slug,
            category.ImageUrl,
            category.Description,
            0
        );
    }

    public async Task<CategoryDto?> UpdateCategoryAsync(int id, UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await unitOfWork.Categories.GetByIdAsync(id, cancellationToken);
        if (category == null)
            return null;

        category.Name = request.Name;
        category.Slug = request.Slug;
        category.ImageUrl = request.ImageUrl;
        category.Description = request.Description;

        // unitOfWork.Categories.Update(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(AllCategoriesCacheKey);
        logger.LogInformation("Cache invalidated for {CacheKey} after update.", AllCategoriesCacheKey);

        return await GetCategoryByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var affectedRows = await unitOfWork.Categories.Query()
            .Where(c => c.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        if (affectedRows > 0)
        {
            await cacheService.RemoveAsync(AllCategoriesCacheKey);
            logger.LogInformation("Cache invalidated for {CacheKey} after deletion.", AllCategoriesCacheKey);
        }

        return affectedRows > 0;
    }
}
