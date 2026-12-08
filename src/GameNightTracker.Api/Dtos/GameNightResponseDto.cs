namespace GameNightTracker.Api.Dtos;

public class GameNightResponseDto
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string Location { get; set; } = string.Empty;
    public int GameId { get; set; }
    public string GameTitle { get; set; } = string.Empty; // read from the Games table
}
