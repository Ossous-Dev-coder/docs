using System.Text;
using Docs.Services;
using Microsoft.AspNetCore.Mvc;

namespace Docs.Controllers;

[ApiController]
[Route("api/documents")]
public sealed class DocumentsController(DocumentIndexingService indexingService) : ControllerBase
{
    private const int MaxFileSize = 64 * 1024;

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileSize + 4096)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (!string.Equals(Path.GetExtension(fileName), ".txt", StringComparison.OrdinalIgnoreCase))
            return Problem(statusCode: 415, detail: "Upload a UTF-8 .txt file.");

        if (file.Length > MaxFileSize)
            return Problem(statusCode: 413, detail: "Text files may be up to 64 KiB.");

        using var bytes = new MemoryStream();
        await file.CopyToAsync(bytes, cancellationToken);
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes.ToArray()).TrimStart('\uFEFF').Trim();
        }
        catch (DecoderFallbackException)
        {
            return Problem(statusCode: 400, detail: "The file must contain valid UTF-8 text.");
        }

        if (text.Length == 0 || text.Contains('\0'))
            return Problem(statusCode: 400, detail: "The file must contain plain text.");

        var result = await indexingService.IndexAsync(fileName, text, cancellationToken);
        return StatusCode(201, new { result.DocumentId, result.ChunkCount });
    }
}
