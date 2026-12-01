using NeNerede.Application.Common;

namespace NeNerede.Application.Auth;

/// <summary>
/// Kayıt, giriş ve token yönetimi sözleşmesi. Application'da tanımlı, gerçeği Infrastructure'da (ASP.NET Core Identity ile).
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Hesap açar (Customer veya Owner) ve giriş yapılmış halde token'ları döndürür.
    /// </summary>
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>
    /// E-posta ve şifreyi doğrular, token'ları döndürür. Hatalı denemeler sayılır, 5. denemede hesap kilitlenir.
    /// </summary>
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);

    /// <summary>
    /// Refresh token karşılığında yeni token çifti verir. Eski refresh token artık çalışmaz.
    /// </summary>
    Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken ct = default);

    /// <summary>
    /// Refresh token'ı iptal eder. İki kez çağrılması zararsızdır.
    /// </summary>
    Task LogoutAsync(LogoutRequest request, CancellationToken ct = default);

    /// <summary>
    /// Kullanıcı kimliğinden (token'daki sub) kullanıcı bilgisini getirir. GET /api/v1/me bunu kullanır.
    /// </summary>
    Task<Result<UserResponse>> GetUserAsync(string userId, CancellationToken ct = default);
}
