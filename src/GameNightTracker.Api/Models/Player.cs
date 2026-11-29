namespace GameNightTracker.Api.Models;

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
}
