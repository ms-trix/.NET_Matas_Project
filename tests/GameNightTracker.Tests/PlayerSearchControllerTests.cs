using GameNightTracker.Api.Controllers;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Services;
using Moq;

namespace GameNightTracker.Tests;

// The service is mocked, so these tests need no database.
public class PlayerSearchControllerTests
{
    [Fact]
    public async Task Search_returns_what_the_service_finds()
    {
        List<PlayerSearchResultDto> found = [new() { Id = 1, Name = "Ada" }];
        var service = new Mock<IPlayerSearchService>();
        service.Setup(s => s.SearchAsync(It.IsAny<PlayerSearchQuery>())).ReturnsAsync(found);
        var controller = new PlayerSearchController(service.Object);

        var result = await controller.Search(new PlayerSearchQuery());

        Assert.Same(found, result.Value);
    }

    [Fact]
    public async Task Search_passes_the_filters_to_the_service()
    {
        var query = new PlayerSearchQuery { Name = "ada", GameTitle = "catan" };
        var service = new Mock<IPlayerSearchService>();
        var controller = new PlayerSearchController(service.Object);

        await controller.Search(query);

        service.Verify(s => s.SearchAsync(query), Times.Once);
    }
}
