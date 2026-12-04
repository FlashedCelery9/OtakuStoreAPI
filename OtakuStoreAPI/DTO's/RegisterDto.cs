using System.ComponentModel.DataAnnotations;

namespace OtakuStoreAPI.DTO_s;

public sealed class RegisterDto
{
    [Required]
    [StringLength(256)]
    public string Username { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються")]
    public string ConfirmPassword { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Address { get; init; }
}
