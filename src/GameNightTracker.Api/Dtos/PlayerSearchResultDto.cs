namespace GameNightTracker.Api.Dtos;

public class PlayerSearchResultDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<PlayerNightDto> Nights { get; set; } = [];
}
