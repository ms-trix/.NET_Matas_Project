namespace GameNightTracker.Api.Models;

public class GameNight
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string Location { get; set; } = string.Empty;
    public int GameId { get; set; }

    public Game Game { get; set; } = null!;
    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
}
