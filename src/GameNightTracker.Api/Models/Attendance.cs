namespace GameNightTracker.Api.Models;

public class Attendance
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public int GameNightId { get; set; }
    public int? Score { get; set; }

    public Player Player { get; set; } = null!;
    public GameNight GameNight { get; set; } = null!;
}
