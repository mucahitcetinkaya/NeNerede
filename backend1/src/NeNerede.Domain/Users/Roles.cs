namespace NeNerede.Domain.Users;

/// <summary>
/// Sistemdeki üç rol. Token içinde ve [Authorize(Roles = ...)] içinde bu adlar kullanılır.
/// Metin yerine sabit kullanırız ki yazım hatası yapılmasın.
/// Customer: müşteri, Owner: esnaf, Admin: yönetici (kendi kendine kayıt olamaz).
/// </summary>
public static class Roles
{
    public const string Customer = "Customer";
    public const string Owner = "Owner";
    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All = [Customer, Owner, Admin];

    /// <summary>Roles a person may choose while registering. Admin is never self-service.</summary>
    public static readonly IReadOnlyList<string> SelfService = [Customer, Owner];
}
