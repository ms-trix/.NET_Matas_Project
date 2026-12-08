namespace GameNightTracker.Api.Dtos;

// One player on a game night.
public class RosterEntryDto
{
    public int AttendanceId { get; set; }
    public int PlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? Score { get; set; }
}
