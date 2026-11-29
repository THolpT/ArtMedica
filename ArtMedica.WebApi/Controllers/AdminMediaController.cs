using ArtMedica.WebApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtMedica.WebApi.Controllers;

[ApiController]
[Route("api/admin-media")]
[Authorize(Roles = "Admin")]
public sealed class AdminMediaController : ControllerBase
{
    private readonly MediaStorageService _storage;
    private readonly ILogger<AdminMediaController> _logger;

    public AdminMediaController(
        MediaStorageService storage,
        ILogger<AdminMediaController> logger)
    {
        _storage = storage;
        _logger = logger;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [IgnoreAntiforgeryToken] // для fetch без токена; для админки под auth — ок
    public async Task<IActionResult> Upload(
        [FromForm] IFormFile? file,
        CancellationToken ct)
    {
        _logger.LogInformation(
            "Media upload: file={Name}, size={Size}, type={Type}",
            file?.FileName, file?.Length, file?.ContentType);

        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Файл не передан" });

        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Разрешены только изображения" });

        var uploaded = await _storage.SaveAsync(file, ct);
        return Ok(new { url = uploaded.Url });
    }
}