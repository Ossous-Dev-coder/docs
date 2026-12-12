using System.Text;
using SmartArchive.Services;
using Microsoft.AspNetCore.Mvc;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Exceptions;

namespace SmartArchive.Controllers;

[ApiController]
[Route("api/documents")]
public sealed class DocumentsController(DocumentIndexingService indexingService) : ControllerBase
{
    private const int MaxTextFileSize = 64 * 1024;
    private const int MaxPdfFileSize = 5 * 1024 * 1024;

    /// <summary>Indexes a UTF-8 text file or a PDF with selectable text and returns its document ID and chunk count.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    // Allow room for multipart headers and boundaries beyond the file size limit.
    [RequestSizeLimit(MaxPdfFileSize + 4096)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        // Strip client directory components regardless of the path separator used.
        var fileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".txt" or ".pdf"))
            return Problem(statusCode: 415, detail: "Upload a UTF-8 .txt file or a .pdf file.");

        if (extension == ".txt" && file.Length > MaxTextFileSize)
            return Problem(statusCode: 413, detail: "Text files may be up to 64 KiB.");
        if (extension == ".pdf" && file.Length > MaxPdfFileSize)
            return Problem(statusCode: 413, detail: "PDF files may be up to 5 MiB.");

        string text;
        try
        {
            if (extension == ".pdf")
            {
                using var stream = file.OpenReadStream();
                text = PdfTextExtractor.Extract(stream, cancellationToken);
            }
            else
            {
                using var bytes = new MemoryStream();
                await file.CopyToAsync(bytes, cancellationToken);
                // Reject malformed UTF-8 before indexing can store replacement characters.
                text = new UTF8Encoding(false, true).GetString(bytes.ToArray()).TrimStart('\uFEFF').Trim();
            }
        }
        catch (DecoderFallbackException)
        {
            return Problem(statusCode: 400, detail: "The file must contain valid UTF-8 text.");
        }
        catch (InvalidDataException exception) when (extension == ".pdf")
        {
            return Problem(statusCode: 422, detail: exception.Message);
        }
        catch (PdfDocumentEncryptedException)
        {
            return Problem(statusCode: 400, detail: "Upload a PDF that can be opened without a password.");
        }
        catch (PdfDocumentFormatException)
        {
            return Problem(statusCode: 400, detail: "The file is not a readable PDF.");
        }

        if (text.Length == 0 || text.Contains('\0'))
            return Problem(statusCode: 400, detail: "The file must contain plain text.");

        var result = await indexingService.IndexAsync(fileName, text, cancellationToken);
        return StatusCode(201, new { result.DocumentId, result.ChunkCount });
    }
}
