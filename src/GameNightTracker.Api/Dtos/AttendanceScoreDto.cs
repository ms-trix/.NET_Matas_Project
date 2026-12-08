namespace GameNightTracker.Api.Dtos;

// Only the score can change. Sending null, or leaving the field out, clears it.
public class AttendanceScoreDto
{
    public int? Score { get; set; }
}
