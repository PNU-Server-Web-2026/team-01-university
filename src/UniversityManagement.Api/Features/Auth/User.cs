using Microsoft.AspNetCore.Identity;

namespace UniversityManagement.Api.Features.Auth;

/// <summary>
/// Користувач системи. Успадковує IdentityUser, тому пароль зберігається
/// лише у вигляді хеша (поле PasswordHash), а не у відкритому вигляді.
/// </summary>
public class User : IdentityUser<int>
{
}
