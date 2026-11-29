using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace UniversityManagement.Api.Features.Auth;

[ApiController]
[Route("api/auth")]
public class AuthController(UserManager<User> userManager) : ControllerBase
{
    /// <summary>
    /// Реєструє нового користувача. Пароль зберігається лише як хеш.
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = new User { UserName = request.Email, Email = request.Email };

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
}
