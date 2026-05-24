using DocIntelligence.Application.Interfaces;
using UglyToad.PdfPig;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text;

namespace DocIntelligence.Infrastructure.Parsing;

/// <summary>
/// Parses PDF, DOCX, and plain text files into raw string content.
/// 
/// Libraries chosen:
/// - PdfPig: pure .NET, no native dependencies (unlike iText7 which needs native libs).
///   Trade-off: doesn't handle scanned PDFs (would need OCR layer like Tesseract for that).
/// - DocumentFormat.OpenXml: official Microsoft library for DOCX. More reliable than third-party parsers.
/// 
/// Future: add IDocumentParserService per content type and use a factory pattern
/// if the number of formats grows.
/// </summary>
public class DocumentParserService : IDocumentParserService
{
    private static readonly HashSet<string> SupportedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "text/plain"
    };

    public bool CanParse(string contentType) => SupportedTypes.Contains(contentType);

    public Task<string> ExtractTextAsync(byte[] fileBytes, string contentType, CancellationToken ct = default)
    {
        var text = contentType.ToLower() switch
        {
            "application/pdf" => ExtractFromPdf(fileBytes),
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => ExtractFromDocx(fileBytes),
            "text/plain" => Encoding.UTF8.GetString(fileBytes),
            _ => throw new NotSupportedException($"Content type '{contentType}' is not supported.")
        };

        return Task.FromResult(NormalizeWhitespace(text));
    }

    private static string ExtractFromPdf(byte[] bytes)
    {
        using var doc = PdfDocument.Open(bytes);
        var sb = new StringBuilder();
        foreach (var page in doc.GetPages())
        {
            sb.AppendLine(page.Text);
        }
        return sb.ToString();
    }

    private static string ExtractFromDocx(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var wordDoc = WordprocessingDocument.Open(stream, false);
        var body = wordDoc.MainDocumentPart?.Document?.Body;
        if (body is null) return string.Empty;

        var sb = new StringBuilder();
        foreach (var para in body.Elements<Paragraph>())
        {
            sb.AppendLine(para.InnerText);
        }
        return sb.ToString();
    }

    private static string NormalizeWhitespace(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text.Trim(), @"\s{3,}", "\n\n");
}
