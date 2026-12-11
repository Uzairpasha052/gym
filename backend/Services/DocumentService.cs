using backend.DTOs.Document;
using backend.Helper;
using backend.Interfaces;
using backend.Models;
using backend.Repo_Interface;
using System.Security.Cryptography;

namespace backend.Services;

public class DocumentService : IDocumentService
{
    private readonly IDocumentRepository _repository;
    private readonly CurrentUserService _currentUser;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    private readonly string[] _allowedExtensions =
    {
        ".pdf", ".docx", ".txt"
    };

    public DocumentService(
        IDocumentRepository repository,
        CurrentUserService currentUser,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        _repository = repository;
        _currentUser = currentUser;
        _environment = environment;
        _configuration = configuration;
    }


    public async Task<DocumentResponseDto> UploadAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new InvalidOperationException("Please select a file.");

        int maxSizeMB =
            _configuration.GetValue<int>("Rag:DocumentStorage:MaxFileSizeInMB", 20);

        long maxSize = (long)maxSizeMB * 1024 * 1024;

        if (file.Length > maxSize)
            throw new InvalidOperationException(
                $"File size cannot exceed {maxSizeMB} MB.");

        string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!_allowedExtensions.Contains(extension))
            throw new InvalidOperationException(
                "Only PDF, DOCX and TXT files are allowed.");

        await ValidateFileContentAsync(file, extension);

        string fileHash;

        await using (var stream = file.OpenReadStream())
        {
            byte[] hash = await SHA256.HashDataAsync(stream);
            fileHash = Convert.ToHexString(hash);
        }

        if (await _repository.ExistsByHashAsync(fileHash))
            throw new InvalidOperationException(
                "This document has already been uploaded.");

        string storagePath =
            _configuration["Rag:DocumentStorage:Path"]
            ?? "App_Data/Documents";

        string directoryPath = Path.Combine(
            _environment.ContentRootPath,
            storagePath);

        Directory.CreateDirectory(directoryPath);

        string storedFileName =
            $"{Guid.NewGuid():N}{extension}";

        string fullPath = Path.Combine(
            directoryPath,
            storedFileName);

        try
        {
            await using (var source = file.OpenReadStream())
            await using (var destination = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await source.CopyToAsync(destination);
            }

            var document = new KnowledgeDocument
            {
                FileName = Path.GetFileName(file.FileName),
                StoredFileName = storedFileName,
                FilePath = fullPath,
                FileType = extension,
                FileSize = file.Length,
                FileHash = fileHash,
                TotalChunks = 0,
                Status = "Pending",
                UploadedBy = _currentUser.UserId
            };

            var saved = await _repository.CreateAsync(document);

            return MapToDto(saved);
        }
        catch
        {
            if (File.Exists(fullPath))
                File.Delete(fullPath);

            throw;
        }
    }

    public async Task<List<DocumentResponseDto>> GetAllAsync()
    {
        var documents = await _repository.GetAllAsync();

        return documents.Select(MapToDto).ToList();
    }

    public async Task<DocumentResponseDto?> GetByIdAsync(int id)
    {
        var document = await _repository.GetByIdAsync(id);

        return document == null ? null : MapToDto(document);
    }

    public async Task<DocumentContentDto?> GetContentAsync(int id)
    {
        var document = await _repository.GetByIdForProcessingAsync(id);
        if (document == null)
            return null;

        return new DocumentContentDto
        {
            Id = document.Id,
            FileName = document.FileName,
            Status = document.Status,
            Content = string.Join("\n\n", document.Chunks
                .OrderBy(chunk => chunk.ChunkIndex)
                .Select(chunk => chunk.Content))
        };
    }

    public async Task DeleteAsync(int id)
    {
        var document = await _repository.GetByIdForProcessingAsync(id);
        if (document == null)
            throw new KeyNotFoundException("Document not found.");

        if (string.Equals(document.Status, "Indexed", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(document.Status, "Completed", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Indexed documents cannot be deleted.");
        }

        if (string.Equals(document.Status, "Processing", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "A document cannot be deleted while it is being processed.");
        }

        await _repository.SoftDeleteAsync(document);

        try
        {
            if (File.Exists(document.FilePath))
                File.Delete(document.FilePath);
        }
        catch (IOException)
        {
            // The document is already removed from the active database records.
        }
        catch (UnauthorizedAccessException)
        {
            // The document is already removed from the active database records.
        }
    }

    private static async Task ValidateFileContentAsync(IFormFile file, string extension)
    {
        await using var stream = file.OpenReadStream();

        byte[] header = new byte[8];
        int bytesRead = await stream.ReadAsync(header.AsMemory(0, 8));

        if (extension == ".pdf")
        {
            string signature = System.Text.Encoding.ASCII
                .GetString(header, 0, Math.Min(bytesRead, 5));

            if (signature != "%PDF-")
                throw new InvalidOperationException("Invalid PDF file.");
        }
        else if (extension == ".docx")
        {
            // DOCX files are ZIP containers.
            if (bytesRead < 4 ||
                header[0] != 0x50 ||
                header[1] != 0x4B)
            {
                throw new InvalidOperationException("Invalid DOCX file.");
            }
        }
        else if (extension == ".txt")
        {
            stream.Position = 0;

            byte[] buffer = new byte[4096];
            int read;

            while ((read = await stream.ReadAsync(buffer)) > 0)
            {
                if (buffer.Take(read).Contains((byte)0))
                    throw new InvalidOperationException(
                        "Invalid text file.");
            }
        }
    }

    private static DocumentResponseDto MapToDto(KnowledgeDocument document)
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
