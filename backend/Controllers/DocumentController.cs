using backend.Authorization;
using backend.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/documents")]
public class DocumentController : ControllerBase
{
    private readonly IDocumentService _service;
    private readonly IDocumentProcessingService _processingService;
    private readonly IDocumentEmbeddingService _embeddingService;

    public DocumentController(IDocumentService service, IDocumentProcessingService processingService, 
        IDocumentEmbeddingService embeddingService)
    {
        _service = service;
        _processingService = processingService;
        _embeddingService = embeddingService;
    }

    //[SidebarAuthorize("/documents")]
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(IFormFile file)
       //[FromForm] IFormFile file)
    {
        try
        {
            var result = await _service.UploadAsync(file);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }


    //[SidebarAuthorize("/documents")]
    [HttpPost("{id}/process")]
    public async Task<IActionResult> Process(int id)
    {
        try
        {
            var result = await _processingService.ProcessAsync(id);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }


    //[SidebarAuthorize("/documents")]
    [HttpPost("{id}/generate-embeddings")]
    public async Task<IActionResult> GenerateEmbeddings(int id)
    {
        try
        {
            var result = await _embeddingService.GenerateAsync(id);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(503, new { message = ex.Message });
        }
    }


    //[SidebarAuthorize("/documents")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    //[SidebarAuthorize("/documents")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var document = await _service.GetByIdAsync(id);

        if (document == null)
            return NotFound(new { message = "Document not found." });

        return Ok(document);
    }

    [HttpGet("{id}/content")]
    public async Task<IActionResult> GetContent(int id)
    {
        var content = await _service.GetContentAsync(id);
        if (content == null)
            return NotFound(new { message = "Document not found." });

        return Ok(content);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }





}
