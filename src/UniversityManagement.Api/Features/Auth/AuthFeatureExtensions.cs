using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace UniversityManagement.Api.Features.Auth;

/// <summary>
/// Extension для реєстрації Identity (реєстрація/логін користувачів).
/// </summary>
public static class AuthFeatureExtensions
{
    /// <summary>
    /// Реєструє ASP.NET Core Identity з локальним EF Core сховищем на AppDbContext.
    /// </summary>
    public static IServiceCollection AddAuthFeature(this IServiceCollection services)
    {
        services.AddIdentityCore<User>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<Data.AppDbContext>();

        return services;
    }
}
