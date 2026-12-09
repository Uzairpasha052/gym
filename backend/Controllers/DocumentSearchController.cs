using backend.DTOs.Documents;
using backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/document-search")]
//[Authorize]
public class DocumentSearchController : ControllerBase
{
    private readonly IDocumentSearchService _searchService;

    public DocumentSearchController(IDocumentSearchService searchService)
    {
        _searchService = searchService;
    }

    [HttpPost]
    public async Task<IActionResult> Search(
       [FromBody] DocumentSearchRequestDto request)
    {
        var results = await _searchService.SearchAsync(request);

        return Ok(new
        {
            query = request.Query,
            totalResults = results.Count,
            results
        });
    }

}
