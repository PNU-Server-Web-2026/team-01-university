using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace UniversityManagement.Api.Features.Auth;

/// <summary>
/// Extension методи для реєстрації Identity (автентифікація/реєстрація користувачів).
/// </summary>
public static class AuthFeatureExtensions
{
    /// <summary>
    /// Реєструє ASP.NET Core Identity з ролями та EF Core сховищем у AppDbContext.
    /// </summary>
    public static IServiceCollection AddAuthFeature(this IServiceCollection services)
    {
        services.AddIdentityCore<User>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<Data.AppDbContext>();

        return services;
    }
}
