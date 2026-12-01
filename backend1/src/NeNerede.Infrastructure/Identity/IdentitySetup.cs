using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NeNerede.Application.Auth;
using NeNerede.Domain.Users;
using NeNerede.Infrastructure.Persistence;

namespace NeNerede.Infrastructure.Identity;

/// <summary>
/// Kimlik ile ilgili kurulumlar: servis kaydı ve ilk roller.
/// </summary>
public static class IdentitySetup
{
    /// <summary>
    /// Kimlik servislerini DI'ya yazar: JWT ayarları (açılışta doğrulanır), Identity kuralları (şifre en az 8 karakter ve rakam,
    /// 5 hatalı denemede 5 dakika kilit, benzersiz e-posta), roller, kullanıcıların bizim veritabanımızda saklanması,
    /// TimeProvider (testte sahte saat verilebilsin diye), ITokenService ve IAuthService.
    /// </summary>
    public static IServiceCollection AddIdentityServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }

    /// <summary>
    /// Üç rolü (Customer, Owner, Admin) yoksa oluşturur. Ayrıca Seed:AdminEmail ve Seed:AdminPassword ayarları doluysa ilk Admin hesabını açar.
    /// Admin dışarıdan kayıtla açılamaz, yalnız buradan.
    /// </summary>
    public static async Task SeedIdentityAsync(IServiceProvider services, CancellationToken ct = default)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // Optional. Set Seed:AdminEmail and Seed:AdminPassword (for example with user-secrets) to create the first admin.
        var configuration = services.GetRequiredService<IConfiguration>();
        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await users.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var admin = new ApplicationUser { UserName = email, Email = email, FullName = "Admin", EmailConfirmed = true };
        var created = await users.CreateAsync(admin, password);
        if (created.Succeeded)
        {
            await users.AddToRoleAsync(admin, Roles.Admin);
        }
    }
}
