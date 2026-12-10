using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameNightTracker.Api.Controllers;

[ApiController]
[Route("api/players/search")]
public class PlayerSearchController(IPlayerSearchService searchService) : ControllerBase
{
    // [FromQuery]: read the filters from the URL, not from a request body.
    [HttpGet]
    public async Task<ActionResult<List<PlayerSearchResultDto>>> Search([FromQuery] PlayerSearchQuery query)
    {
        return await searchService.SearchAsync(query);
    }
}
