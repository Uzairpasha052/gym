namespace backend.Models;

public class KnowledgeDocument
{
    public int Id { get; set; }

    public string FileName { get; set; } = null!;

    public string StoredFileName { get; set; } = null!;

    public string FilePath { get; set; } = null!;

    public string FileType { get; set; } = null!;

    public long FileSize { get; set; }

    public string FileHash { get; set; } = null!;

    public int TotalChunks { get; set; }

    // Processing status:
    // Pending, Processing, Indexed, Failed
    public string Status { get; set; } = "Pending";

    public string? ErrorMessage { get; set; }

    public int? UploadedBy { get; set; }

    public User? Uploader { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; } = false;

    public ICollection<DocumentChunk> Chunks { get; set; }
        = new List<DocumentChunk>();

}
