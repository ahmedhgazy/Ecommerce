using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Products;

namespace EcommerceApi.Application.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductListDto>> GetProductsAsync(ProductQueryParams queryParams, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<ProductListDto>> GetFlashSalesAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<ProductListDto>> GetBestSellingAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<ProductListDto>> GetNewArrivalsAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto?> UpdateProductAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteProductAsync(int id, CancellationToken cancellationToken = default);
}
