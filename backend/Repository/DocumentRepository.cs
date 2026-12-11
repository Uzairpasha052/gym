using backend.Data;
using backend.Models;
using backend.Repo_Interface;
using DocumentFormat.OpenXml.InkML;
using Microsoft.EntityFrameworkCore;

namespace backend.Repository;

public class DocumentRepository(AppDbContext context) : IDocumentRepository
{
    public async Task<KnowledgeDocument> CreateAsync(KnowledgeDocument document)
    {
        await context.KnowledgeDocuments.AddAsync(document);
        await context.SaveChangesAsync();

        return document;
    }

    public Task<List<KnowledgeDocument>> GetAllAsync()
    {
        return context.KnowledgeDocuments
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.UploadedAt)
            .ToListAsync();
    }


    public Task<KnowledgeDocument?> GetByIdAsync(int id)
    {
        return context.KnowledgeDocuments
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }

    public Task<bool> ExistsByHashAsync(string fileHash)
    {
        return context.KnowledgeDocuments
            .AnyAsync(x => x.FileHash == fileHash && !x.IsDeleted);
    }

    public async Task<bool> UpdateAsync(KnowledgeDocument document)
    {
        context.KnowledgeDocuments.Update(document);

        return await context.SaveChangesAsync() > 0;
    }

    public async Task<bool> SoftDeleteAsync(KnowledgeDocument document)
    {
        context.DocumentChunks.RemoveRange(document.Chunks);
        document.IsDeleted = true;
        document.IsActive = false;
        context.KnowledgeDocuments.Update(document);
        return await context.SaveChangesAsync() > 0;
    }



    public Task<KnowledgeDocument?> GetByIdForProcessingAsync(int id)
    {
        return context.KnowledgeDocuments
            .Include(x => x.Chunks)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }

    public async Task<bool> SaveChunksAsync(
        KnowledgeDocument document,
        List<DocumentChunk> chunks)
    {
        // Remove old chunks if this document is being processed again.
        context.DocumentChunks.RemoveRange(document.Chunks);

        // Save the newly generated chunks.
        await context.DocumentChunks.AddRangeAsync(chunks);

        document.Chunks = chunks;

        return await context.SaveChangesAsync() > 0;
    }

    public async Task<List<DocumentChunk>> GetChunksByVectorIdsAsync(
    List<Guid> vectorIds)
    {
        return await context.DocumentChunks
            .Include(c => c.Document)
            .Where(c =>
                vectorIds.Contains(c.VectorId) &&
                c.Document.IsActive &&
                !c.Document.IsDeleted &&
                c.Document.Status == "Indexed")
            .ToListAsync();
    }


}
