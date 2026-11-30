using Microsoft.AspNetCore.Http;

namespace EcommerceApi.Application.Interfaces;

public interface IPhotoService
{
    Task<string> AddPhotoAsync(IFormFile file);
    Task<string?> DeletePhotoAsync(string publicId);
}
