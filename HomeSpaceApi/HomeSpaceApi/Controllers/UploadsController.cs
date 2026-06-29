using HomeSpaceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeSpaceApi.Controllers;

[ApiController]
[Authorize]
[Route("api/uploads")]
public sealed class UploadsController : ControllerBase
{
    private const long MaxImageSize = 8 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions =
        [".jpg", ".jpeg", ".png", ".webp", ".heic"];

    [HttpPost("listing-images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxImageSize)]
    public async Task<ActionResult<UploadResponse>> UploadListingImage(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return BadRequest("Фото не прикреплено.");
        }

        if (file.Length == 0)
        {
            return BadRequest("Файл пустой.");
        }

        if (file.Length > MaxImageSize)
        {
            return BadRequest("Фото должно быть меньше 8 МБ.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest("Можно загрузить только изображение JPG, PNG, WEBP или HEIC.");
        }

        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(file.ContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Можно загрузить только изображение.");
        }

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "listings");
        Directory.CreateDirectory(uploadsPath);

        var filePath = Path.Combine(uploadsPath, fileName);
        await using (var stream = System.IO.File.Create(filePath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var relativeUrl = $"/uploads/listings/{fileName}";
        var publicUrl = $"{Request.Scheme}://{Request.Host}{relativeUrl}";
        return Ok(new UploadResponse(publicUrl));
    }
}
