namespace GameNightTracker.Api.Models;

public class Game
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int MinPlayers { get; set; }
    public int MaxPlayers { get; set; }

    public ICollection<GameNight> GameNights { get; set; } = new List<GameNight>();
}
