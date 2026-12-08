using System.ComponentModel.DataAnnotations;

namespace GameNightTracker.Api.Dtos;

// Used for both POST and PUT.
public class GameNightWriteDto
{
    private string _location = string.Empty;

    // Nullable, so a request without a date is a 400 and not saved as 0001-01-01.
    [Required]
    public DateOnly? Date { get; set; }

    [Required]
    [StringLength(200)]
    public string Location
    {
        get => _location;
        set => _location = value?.Trim() ?? string.Empty;
    }

    [Range(1, int.MaxValue)]
    public int GameId { get; set; }
}
