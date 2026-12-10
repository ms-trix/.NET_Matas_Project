namespace GameNightTracker.Api.Dtos;

// One game night a player attended.
public class PlayerNightDto
{
    public int GameNightId { get; set; }
    public DateOnly Date { get; set; }
    public string GameTitle { get; set; } = string.Empty;
    public int? Score { get; set; }
}
