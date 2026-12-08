namespace GameNightTracker.Api.Dtos;

public class AttendanceResponseDto
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public int GameNightId { get; set; }
    public int? Score { get; set; }
}
