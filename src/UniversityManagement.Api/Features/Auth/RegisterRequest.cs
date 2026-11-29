using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.Api.Features.Auth;

/// <summary>
/// Запит на реєстрацію нового користувача.
/// </summary>
public sealed class RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}
