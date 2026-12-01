using Microsoft.AspNetCore.Identity;

namespace NeNerede.Infrastructure.Identity;

/// <summary>
/// Sistemin kullanıcısı. Hazır IdentityUser'a (e-posta, şifre özeti, kilit bilgisi...) ad soyad ve kayıt tarihi ekler.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
