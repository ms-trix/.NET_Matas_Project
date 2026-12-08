namespace GameNightTracker.Api.Dtos;

public class GameNightResponseDto
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string Location { get; set; } = string.Empty;
    public int GameId { get; set; }
}
