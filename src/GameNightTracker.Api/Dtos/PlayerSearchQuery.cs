using System.ComponentModel.DataAnnotations;
using GameNightTracker.Api.Models;

namespace GameNightTracker.Api.Dtos;

// The search filters from the URL. Every one is optional.
public class PlayerSearchQuery : IValidatableObject
{
    // The only values sortBy may have, and the Player property each one sorts on.
    public static readonly IReadOnlyDictionary<string, string> SortFields =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = nameof(Player.Name),
            ["email"] = nameof(Player.Email)
        };

    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? GameTitle { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? SortBy { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // False when either date is missing.
        if (From > To)
        {
            yield return new ValidationResult(
                "From must be on or before To.",
                [nameof(From), nameof(To)]);
        }

        if (!string.IsNullOrWhiteSpace(SortBy) && !SortFields.ContainsKey(SortBy))
        {
            yield return new ValidationResult(
                "SortBy must be name or email.",
                [nameof(SortBy)]);
        }
    }
}
