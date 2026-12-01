using NeNerede.Application;
using NeNerede.Infrastructure;
using NeNerede.Infrastructure.Persistence;
using Scalar.AspNetCore;

// AŞAMA 1: ALIŞVERİŞ LİSTESİ. builder ayarları toplar (appsettings, user-secrets, ortam) ve boş bir servis listesi (builder.Services) verir.
// Aşağıdaki satırlar o listeye yazar; hiçbir servis henüz çalışmaz.
var builder = WebApplication.CreateBuilder(args);

// Application projesinin servislerini listeye yaz (konum, kategori, dükkan servisleri).
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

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

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
// Controller sınıflarının [Route] adreslerini gerçekten bağlar.
app.MapControllers();

// Web sunucusunu (Kestrel) başlatır ve uygulama kapanana kadar burada bekler. İstekler artık yukarıda kurulan yoldan geçer.
app.Run();

public partial class Program;
