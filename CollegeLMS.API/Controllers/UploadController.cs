using CollegeLMS.API.Dtos;
using CollegeLMS.API.Response;
using CollegeLMS.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CollegeLMS.API.Controllers;

[ApiController]
[Route("api/upload")]
[Produces("application/json")]
public class UploadController : ControllerBase
{
    private static readonly string[] AllowedMimeTypes = ["image/jpeg", "image/png"];
    private const long MaxFileSize = 10 * 1024 * 1024;

    [HttpPost]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Roles = "Admin")]
    [Consumes("multipart/form-data")]
    [SwaggerOperation(Summary = "Загрузить изображение для новости (только Admin)")]
    [SwaggerResponse(200, "Изображение загружено", typeof(Result<UploadResponse>))]
    [SwaggerResponse(400, "Некорректный файл", typeof(ErrorResponse))]
    [SwaggerResponse(401, "Не авторизован", typeof(ErrorResponse))]
    [SwaggerResponse(403, "Доступ запрещён", typeof(ErrorResponse))]
    [SwaggerResponse(500, "Ошибка сервера", typeof(ErrorResponse))]
    [ProducesResponseType(typeof(Result<UploadResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<ActionResult<Result<UploadResponse>>> Upload(
        IFormFile file,
        CancellationToken ct
    )
    {
        if (file is null || file.Length == 0)
            return BadRequest(Result<UploadResponse>.Fail("Файл не выбран", 400));

        if (!AllowedMimeTypes.Contains(file.ContentType))
            return BadRequest(Result<UploadResponse>.Fail("Разрешены только JPEG и PNG", 400));

        var fileId = Guid.NewGuid();
        var uploadsDir = Path.Combine("uploads", "news");
        Directory.CreateDirectory(uploadsDir);

        var outputPath = Path.Combine(uploadsDir, $"{fileId}.jpg");

        await using var inputStream = file.OpenReadStream();
        using var loaded = ImageProcessor.Load(inputStream);
        using var scaled = ImageProcessor.ScaleToWidth(loaded, 1200);
        using var framed = ImageProcessor.FitHeight(scaled, 600);

        await ImageProcessor.SaveJpegAsync(framed, outputPath, 85, ct);

        var url = $"/uploads/news/{fileId}.jpg";

        return Ok(Result<UploadResponse>.Ok(new UploadResponse { Url = url }));
    }
}
