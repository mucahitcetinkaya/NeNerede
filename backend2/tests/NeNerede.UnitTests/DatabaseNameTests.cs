using Microsoft.Data.SqlClient;
using NeNerede.Infrastructure.Persistence;

namespace NeNerede.UnitTests;

public class DatabaseNameTests
{
    private const string Server = "Server=localhost;User Id=app;Password=secret;Encrypt=True;TrustServerCertificate=True";

    private static SqlConnectionStringBuilder Parse(string connectionString) => new(connectionString);

    [Fact]
    public void Configured_name_replaces_the_database_in_the_connection_string()
    {
        var result = Parse(DatabaseName.Apply(Server + ";Database=NeNerede", "NeNerede2"));

        Assert.Equal("NeNerede2", result.InitialCatalog);
        Assert.Equal("localhost", result.DataSource);
        Assert.Equal("app", result.UserID);
        Assert.Equal("secret", result.Password);
    }

    [Fact]
    public void Connection_string_without_a_database_gets_one()
    {
        var result = Parse(DatabaseName.Apply(Server, "NeNerede0"));

        Assert.Equal("NeNerede0", result.InitialCatalog);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void No_configured_name_leaves_the_connection_string_unchanged(string? name)
    {
        var original = Server + ";Database=NeNerede";

        Assert.Equal(original, DatabaseName.Apply(original, name));
    }

    [Fact]
    public void A_name_cannot_add_other_connection_settings()
    {
        var result = Parse(DatabaseName.Apply(Server, "Evil;Password=stolen"));

        Assert.Equal("Evil;Password=stolen", result.InitialCatalog);
        Assert.Equal("secret", result.Password);
    }
}
