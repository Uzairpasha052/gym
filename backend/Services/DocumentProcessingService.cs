using backend.DTOs.Document;
using backend.Interfaces;
using backend.Models;
using backend.Repo_Interface;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;


namespace backend.Services;

public class DocumentProcessingService : IDocumentProcessingService
{
    private readonly IDocumentRepository _repository;

    private const int ChunkSize = 1000;
    private const int ChunkOverlap = 150;

    public DocumentProcessingService(
        IDocumentRepository repository)
    {
        _repository = repository;
    }

    public async Task<DocumentResponseDto> ProcessAsync(int documentId)
    {
        var document =
           await _repository.GetByIdForProcessingAsync(documentId);

        if (document == null)
            throw new KeyNotFoundException("Document not found.");

        try
        {
            document.Status = "Processing";
            document.ErrorMessage = null;

            await _repository.UpdateAsync(document);

            if (!File.Exists(document.FilePath))
                throw new FileNotFoundException(
                    "The uploaded document file could not be found.");

            // 1. Extract text
            string extractedText = await ExtractTextAsync(document);

            if (string.IsNullOrWhiteSpace(extractedText))
                throw new InvalidOperationException(
                    "No readable text was found in this document.");

            // 2. Split text into chunks
            var chunkContents = SplitIntoChunks(extractedText);

            // 3. Create database chunk records
            var chunks = chunkContents
                .Select((content, index) => new DocumentChunk
                {
                    DocumentId = document.Id,
                    ChunkIndex = index,
                    Content = content,
                    VectorId = Guid.NewGuid()
                })
                .ToList();

            // 4. Save chunks in SQL Server
            document.TotalChunks = chunks.Count;
            document.Status = "Chunked";
            document.ErrorMessage = null;
            document.ProcessedAt = DateTime.UtcNow;

            await _repository.SaveChunksAsync(document, chunks);
        }
        catch (Exception ex)
        {
            document.Status = "Failed";
            document.ErrorMessage = ex.Message.Length > 2000
                ? ex.Message[..2000]
                : ex.Message;

            document.ProcessedAt = null;

            await _repository.UpdateAsync(document);
        }
        return MapToDto(document);
    }

    private static async Task<string> ExtractTextAsync(
        KnowledgeDocument document)
    {
        string extension = document.FileType.ToLowerInvariant();

        switch (extension)
        {
            case ".txt":
                return await File.ReadAllTextAsync(document.FilePath);

            case ".pdf":
                {
                    var text = new System.Text.StringBuilder();

                    using var pdf = PdfDocument.Open(document.FilePath);

                    foreach (var page in pdf.GetPages())
                    {
                        text.AppendLine(page.Text);
                    }

                    return text.ToString();
                }

            case ".docx":
                {
                    using var wordDocument =
                        WordprocessingDocument.Open(document.FilePath, false);

                    return wordDocument.MainDocumentPart?
                        .Document?
                        .Body?
                        .InnerText ?? string.Empty;
                }

            default:
                throw new InvalidOperationException(
                    "Unsupported document format.");
        }
    }

    private static List<string> SplitIntoChunks(string text)
    {
        var chunks = new List<string>();

        text = text.Trim();

        int start = 0;

        while (start < text.Length)
        {
            int end = Math.Min(start + ChunkSize, text.Length);

            // Try to finish at a word boundary.
            if (end < text.Length)
            {
                int boundary = text.LastIndexOfAny(
                    new[] { ' ', '\n', '\r', '\t' },
                    end - 1,
                    end - start);

                if (boundary > start)
                    end = boundary;
            }

            string chunk = text[start..end].Trim();

            if (!string.IsNullOrWhiteSpace(chunk))
                chunks.Add(chunk);

            if (end >= text.Length)
                break;

            // Move forward while retaining some overlap.
            int nextStart = Math.Max(start + 1, end - ChunkOverlap);

            while (nextStart < end &&
                   !char.IsWhiteSpace(text[nextStart]))
            {
                nextStart++;
            }

            start = nextStart;
        }

        return chunks;
    }

    private static DocumentResponseDto MapToDto(
        KnowledgeDocument document)
    {
        return new DocumentResponseDto
        {
            Id = document.Id,
            FileName = document.FileName,
            FileType = document.FileType,
            FileSize = document.FileSize,
            TotalChunks = document.TotalChunks,
            Status = document.Status,
            ErrorMessage = document.ErrorMessage,
            UploadedAt = document.UploadedAt,
            ProcessedAt = document.ProcessedAt
        };
    }

}
