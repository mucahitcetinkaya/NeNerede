using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NeNerede.Application.Auth;
using NeNerede.Infrastructure.Identity;
using NeNerede.Infrastructure.Persistence;

namespace NeNerede.UnitTests.Auth;

/// <summary>A clock the test can move forward, so token expiry can be tested without waiting.</summary>
public sealed class TestClock : TimeProvider
{
    // Starts at the real time, because the JWT library checks token lifetimes against the real clock.
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

/// <summary>
/// Builds the real Identity services on top of an in-memory database, so auth logic runs without SQL Server.
/// Every call uses a new scope, like a new HTTP request would.
/// </summary>
public sealed class AuthHarness : IDisposable
{
    public const string Password = "Passw0rd1";

    private readonly ServiceProvider _provider;

    public TestClock Clock { get; } = new();

    public JwtOptions Jwt { get; }

    public AuthHarness()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:SigningKey"] = new string('k', 40),
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "30"
            })
            .Build();

        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityServices(configuration);
        services.AddSingleton<TimeProvider>(Clock);

        _provider = services.BuildServiceProvider();
        Jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;

        using var scope = _provider.CreateScope();
        IdentitySetup.SeedIdentityAsync(scope.ServiceProvider).GetAwaiter().GetResult();
    }

    public async Task<T> RunAsync<T>(Func<IAuthService, Task<T>> action)
    {
        using var scope = _provider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<IAuthService>());
    }

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = _provider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public Task<NeNerede.Application.Common.Result<AuthResponse>> RegisterAsync(
        string email = "ali@example.com", string role = "Customer", string password = Password)
        => RunAsync(auth => auth.RegisterAsync(new RegisterRequest(email, password, "Ali Veli", role)));

    public Task<NeNerede.Application.Common.Result<AuthResponse>> LoginAsync(
        string email = "ali@example.com", string password = Password)
        => RunAsync(auth => auth.LoginAsync(new LoginRequest(email, password)));

    public Task<NeNerede.Application.Common.Result<AuthResponse>> RefreshAsync(string refreshToken)
        => RunAsync(auth => auth.RefreshAsync(new RefreshRequest(refreshToken)));

    public void Dispose() => _provider.Dispose();
}
