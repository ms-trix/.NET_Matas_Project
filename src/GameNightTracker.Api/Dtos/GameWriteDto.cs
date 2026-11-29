using System.ComponentModel.DataAnnotations;

namespace GameNightTracker.Api.Dtos;

// Used for both POST and PUT.
public class GameWriteDto : IValidatableObject
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int MinPlayers { get; set; }

    [Range(1, int.MaxValue)]
    public int MaxPlayers { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinPlayers > MaxPlayers)
        {
            yield return new ValidationResult(
                "MinPlayers must be less than or equal to MaxPlayers.",
                [nameof(MinPlayers), nameof(MaxPlayers)]);
        }
    }
}
