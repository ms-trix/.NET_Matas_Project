using GameNightTracker.Api.Dtos;

namespace GameNightTracker.Api.Services;

public interface IPlayerSearchService
{
    Task<List<PlayerSearchResultDto>> SearchAsync(PlayerSearchQuery query);
}
