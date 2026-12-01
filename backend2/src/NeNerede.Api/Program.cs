using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using NeNerede.Application;
using NeNerede.Infrastructure;
using NeNerede.Infrastructure.Identity;
using NeNerede.Infrastructure.Persistence;
using Scalar.AspNetCore;

// AŞAMA 1: ALIŞVERİŞ LİSTESİ. builder ayarları toplar (appsettings, user-secrets, ortam) ve boş bir servis listesi (builder.Services) verir.
// Aşağıdaki satırlar o listeye yazar; hiçbir servis henüz çalışmaz.
var builder = WebApplication.CreateBuilder(args);

// Application projesinin servislerini listeye yaz (konum, kategori, dükkan servisleri).
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Enums travel as names ("Monday", "Draft"), which is easier for mobile and web code to read than numbers.
builder.Services.AddControllers()
    .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// Clients send "Authorization: Bearer <access token>". The rules come from the Jwt settings.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = jwt.Value.ToValidationParameters();
    });
builder.Services.AddAuthorization();

// Sign-up and sign-in are the endpoints guessers attack, so they get a small per-IP limit.
var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 20);
builder.Services.AddRateLimiter(limiter =>
{
    limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    limiter.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authPermitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

// Development only: lets the Expo web build and local tools call the API from another origin.
builder.Services.AddCors(options =>
    options.AddPolicy("Development", policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// Dönüm noktası: liste hazır uygulamaya dönüşür. AŞAMA 2 başlar: ara katmanlar sıralanır, adresler bağlanır, sunucu başlar.
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseCors("Development");
    app.MapOpenApi();
    app.MapScalarApiReference();

    // Create the database if it is missing, apply migrations and seed data on startup.
    await DatabaseInitializer.InitializeAsync(app.Services, includeDemoData: true);
}
else
{
    app.UseExceptionHandler();
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Her istek şu sırayla geçer: hız sınırı -> kimlik doğrulama (kimsin?) -> yetkilendirme (iznin var mı?) -> controller. SIRA ÖNEMLİ.
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
// Controller sınıflarının [Route] adreslerini gerçekten bağlar.
app.MapControllers();

// Web sunucusunu (Kestrel) başlatır ve uygulama kapanana kadar burada bekler. İstekler artık yukarıda kurulan yoldan geçer.
app.Run();

public partial class Program;
