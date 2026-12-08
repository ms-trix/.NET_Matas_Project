using System.ComponentModel.DataAnnotations;

namespace GameNightTracker.Api.Dtos;

// A player joining a game night.
public class AttendanceCreateDto
{
    [Range(1, int.MaxValue)]
    public int PlayerId { get; set; }

    [Range(1, int.MaxValue)]
    public int GameNightId { get; set; }

    public int? Score { get; set; }
}
