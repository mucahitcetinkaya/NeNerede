using Microsoft.Data.SqlClient;

namespace NeNerede.Infrastructure.Persistence;

/// <summary>
/// Her sürüm klasörü kendi veritabanını kullanır (NeNerede0, NeNerede1, ...). Ad, klasörün appsettings.json dosyasındaki Database:Name'den gelir.
/// Gizli bağlantı dizesi (user-secrets) yalnız sunucu, kullanıcı ve şifre taşısa yeter.
/// </summary>
public static class DatabaseName
{
    public const string SettingName = "Database:Name";

    /// <summary>
    /// Bağlantı dizesindeki veritabanı adını verilen adla değiştirir. Ad boşsa dize aynen döner.
    /// SqlConnectionStringBuilder kullanılır: ad içine 'Password=...' gibi bir şey yazılsa bile ayar olarak yorumlanmaz, tamamı ad olur.
    /// </summary>
    public static string Apply(string connectionString, string? databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            return connectionString;
        }

        // The builder escapes the value, so a name cannot smuggle in other connection settings.
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = databaseName.Trim()
        };
        return builder.ConnectionString;
    }
}
