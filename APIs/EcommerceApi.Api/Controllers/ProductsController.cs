using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.DTOs.Products;
using EcommerceApi.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcommerceApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductsController(
    IProductService productService,
    IPhotoService photoService,
    IValidator<CreateProductRequest> createValidator,
    IValidator<UpdateProductRequest> updateValidator) : ControllerBase
{
    private readonly IProductService _productService = productService;
    private readonly IPhotoService _photoService = photoService;
    private readonly IValidator<CreateProductRequest> _createValidator = createValidator;
    private readonly IValidator<UpdateProductRequest> _updateValidator = updateValidator;


    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetProducts(
        [FromQuery] ProductQueryParams queryParams,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetProductsAsync(queryParams, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.SuccessResponse(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetProduct(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetProductByIdAsync(id, cancellationToken);
        if (product == null)
            return NotFound(ApiResponse<ProductDto>.ErrorResponse("Product not found"));

        return Ok(ApiResponse<ProductDto>.SuccessResponse(product));
    }

    [HttpGet("flash-sales")]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetFlashSales(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 8,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetFlashSalesAsync(pageNumber, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.SuccessResponse(result));
    }

    [HttpGet("best-selling")]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetBestSelling(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 8,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetBestSellingAsync(pageNumber, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.SuccessResponse(result));
    }

    [HttpGet("new-arrivals")]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetNewArrivals(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 8,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetNewArrivalsAsync(pageNumber, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProductDto>>> CreateProduct(
        [FromForm] CreateProductApiRequest apiRequest,
        CancellationToken cancellationToken)
    {
        var uploadedImageUrls = new List<string>();

        // Upload images
        if (apiRequest.ImageFiles != null && apiRequest.ImageFiles.Count > 0)
        {
            foreach (var file in apiRequest.ImageFiles)
            {
                var url = await _photoService.AddPhotoAsync(file);
                uploadedImageUrls.Add(url);
            }
        }

        // Use first image as main if not provided
        var mainImageUrl = apiRequest.ImageUrl;
        if (string.IsNullOrEmpty(mainImageUrl) && uploadedImageUrls.Count > 0)
        {
            mainImageUrl = uploadedImageUrls[0];
        }

        var request = new CreateProductRequest(
            apiRequest.Name,
            apiRequest.Description,
            apiRequest.Price,
            apiRequest.Rating,
            apiRequest.InStock,
            apiRequest.AvailableQuantity,
            apiRequest.Discount,
            mainImageUrl ?? "",
            apiRequest.IsNew,
            apiRequest.IsFlashSale,
            apiRequest.IsBestSelling,
            apiRequest.CategoryId,
            uploadedImageUrls,
            null
        );

        var validationResult = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
            return BadRequest(ApiResponse<ProductDto>.ErrorResponse("Validation failed",
                [.. validationResult.Errors.Select(e => e.ErrorMessage)]));

        var product = await _productService.CreateProductAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetProduct),
             new { id = product.Id },
            ApiResponse<ProductDto>.SuccessResponse(product, "Product created successfully"));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> UpdateProduct(
        int id,
        [FromForm] UpdateProductApiRequest apiRequest,
        CancellationToken cancellationToken)
    {

        var uploadedImageUrls = new List<string>();
        if (apiRequest.ImageFiles != null)
        {
            foreach (var file in apiRequest.ImageFiles)
            {
                var url = await _photoService.AddPhotoAsync(file);
                uploadedImageUrls.Add(url);
            }
        }


        var mainImageUrl = apiRequest.ImageUrl;
        if (string.IsNullOrEmpty(mainImageUrl) && uploadedImageUrls.Count > 0)
        {
            mainImageUrl = uploadedImageUrls[0];
        }

        var request = new UpdateProductRequest(
            apiRequest.Name,
            apiRequest.Description,
            apiRequest.Price,
            apiRequest.Rating,
            apiRequest.InStock,
            apiRequest.AvailableQuantity,
            apiRequest.Discount,
            mainImageUrl ?? "",
            apiRequest.IsNew,
            apiRequest.IsFlashSale,
            apiRequest.IsBestSelling,
            apiRequest.CategoryId,
            uploadedImageUrls,
            apiRequest.ImagesToDelete
        );

        var validationResult = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
            return BadRequest(ApiResponse<ProductDto>.ErrorResponse("Validation failed",
                [.. validationResult.Errors.Select(e => e.ErrorMessage)]));

        var product = await _productService.UpdateProductAsync(id, request, cancellationToken);
        if (product == null)
            return NotFound(ApiResponse<ProductDto>.ErrorResponse("Product not found"));

        return Ok(ApiResponse<ProductDto>.SuccessResponse(product, "Product updated successfully"));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var result = await _productService.DeleteProductAsync(id, cancellationToken);
        if (!result)
            return NotFound(ApiResponse<bool>.ErrorResponse("Product not found"));

        return Ok(ApiResponse<bool>.SuccessResponse(true, "Product deleted successfully"));
    }
}

// API DTOs with IFormFile support
public record CreateProductApiRequest(
    string Name,
    string Description,
    decimal Price,
    int Rating,
    bool InStock,
    int AvailableQuantity,
    int Discount,
    string? ImageUrl,
    bool IsNew,
    bool IsFlashSale,
    bool IsBestSelling,
    int CategoryId,
    List<IFormFile>? ImageFiles
);

public record UpdateProductApiRequest(
    string Name,
    string Description,
    decimal Price,
    int Rating,
    bool InStock,
    int AvailableQuantity,
    int Discount,
    string? ImageUrl,
    bool IsNew,
    bool IsFlashSale,
    bool IsBestSelling,
    int CategoryId,
    List<IFormFile>? ImageFiles,
    List<string>? ImagesToDelete
);
