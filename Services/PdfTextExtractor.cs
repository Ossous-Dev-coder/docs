using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace SmartArchive.Services;

internal static class PdfTextExtractor
{
    private const int MaxTextLength = 100_000;

    /// <summary>Extracts selectable PDF text in page order.</summary>
    /// <exception cref="InvalidDataException">
    /// The PDF has no selectable text or the combined output exceeds the character limit.
    /// </exception>
    public static string Extract(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = PdfDocument.Open(stream);
        var text = new StringBuilder();

        for (var pageNumber = 1; pageNumber <= document.NumberOfPages; pageNumber++)
        {
            // PdfPig extracts each page synchronously, so cancellation is checked between pages.
            cancellationToken.ThrowIfCancellationRequested();
            var pageText = ContentOrderTextExtractor.GetText(document.GetPage(pageNumber)).Trim();
            if (pageText.Length == 0)
                continue;

            const string pageSeparator = "\n\n";
            // Count the separator against the output limit before appending any part of the page.
            var separatorLength = text.Length == 0 ? 0 : pageSeparator.Length;
            if (pageText.Length > MaxTextLength - text.Length - separatorLength)
                throw new InvalidDataException($"The PDF may contain up to {MaxTextLength:N0} characters of extracted text.");

            if (text.Length > 0)
                text.Append(pageSeparator);
            text.Append(pageText);
        }

        if (text.Length == 0)
            throw new InvalidDataException("The PDF contains no selectable text. Scanned PDFs require OCR.");

        return text.ToString();
    }
}
