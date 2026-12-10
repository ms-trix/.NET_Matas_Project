using System.ComponentModel.DataAnnotations;

namespace GameNightTracker.Api.Dtos;

// The search filters from the URL. Every one is optional.
public class PlayerSearchQuery : IValidatableObject
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? GameTitle { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // False when either date is missing.
        if (From > To)
        {
            yield return new ValidationResult(
                "From must be on or before To.",
                [nameof(From), nameof(To)]);
        }
    }
}
