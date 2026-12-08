using System.ComponentModel.DataAnnotations;

namespace GameNightTracker.Api.Dtos;

// Used for both POST and PUT.
// The setters clean the input, so validation, the duplicate check and the database all see the same value.
public class PlayerWriteDto
{
    private string _name = string.Empty;
    private string _email = string.Empty;

    [Required]
    [StringLength(200)]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    // Lowercase, so Ada@x.com and ada@x.com count as the same email.
    [Required]
    [EmailAddress]
    [StringLength(320)]
    public string Email
    {
        get => _email;
        set => _email = value?.Trim().ToLowerInvariant() ?? string.Empty;
    }
}
