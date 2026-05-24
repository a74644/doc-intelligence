namespace DocIntelligence.Application.Interfaces;

public interface IDocumentParserService
{
    /// <summary>Extracts raw text from PDF, DOCX, or TXT file bytes.</summary>
    Task<string> ExtractTextAsync(byte[] fileBytes, string contentType, CancellationToken ct = default);
    bool CanParse(string contentType);
}
