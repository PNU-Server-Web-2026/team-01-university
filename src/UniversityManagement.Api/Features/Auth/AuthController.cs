using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace UniversityManagement.Api.Features.Auth;

[ApiController]
[Route("api/auth")]
public class AuthController(UserManager<User> userManager) : ControllerBase
{
    /// <summary>
    /// Створює нового користувача. Пароль зберігається лише як хеш.
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = new User { UserName = request.Email, Email = request.Email };

        try
        {
            var result = await userManager.CreateAsync(user, request.Password);

            if (result.Succeeded)
            {
                return StatusCode(StatusCodes.Status201Created);
            }

            if (result.Errors.Any(e =>
                    e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                        or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                return Conflict(new { errors = result.Errors.Select(e => e.Description) });
            }

            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        }
        catch (DbUpdateException ex) when (IsUserNameUniqueViolation(ex))
        {
            return Conflict(new
            {
                errors = new[]
                {
                    "User with this email is already registered."
                }
            });
        }
    }

    private static bool IsUserNameUniqueViolation(DbUpdateException exception)
    {
        // Race condition: two concurrent requests pass duplicate checks and hit
        // the unique index on NormalizedUserName (UserNameIndex).
        if (exception.InnerException is PostgresException postgresException)
        {
            return postgresException.SqlState == PostgresErrorCodes.UniqueViolation
                && string.Equals(postgresException.ConstraintName, "UserNameIndex", StringComparison.Ordinal);
        }

        // SQLite (used in integration tests) surfaces the same unique index violation.
        var message = exception.InnerException?.Message ?? exception.Message;
        return message.Contains("UserNameIndex", StringComparison.OrdinalIgnoreCase)
            || message.Contains("NormalizedUserName", StringComparison.OrdinalIgnoreCase);
    }
}
