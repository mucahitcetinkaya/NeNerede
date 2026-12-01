using Microsoft.IdentityModel.JsonWebTokens;
using NeNerede.Application.Common;

namespace NeNerede.UnitTests.Auth;

public class RegistrationAndLoginTests : IDisposable
{
    private readonly AuthHarness _auth = new();

    public void Dispose() => _auth.Dispose();

    [Theory]
    [InlineData("Customer")]
    [InlineData("Owner")]
    public async Task Register_creates_the_account_with_the_chosen_role(string role)
    {
        var result = await _auth.RegisterAsync(role: role);

        Assert.True(result.IsSuccess);
        Assert.Equal([role], result.Value.User.Roles);
        Assert.Equal("ali@example.com", result.Value.User.Email);
        Assert.False(string.IsNullOrEmpty(result.Value.RefreshToken));
    }

    [Fact]
    public async Task Access_token_is_signed_and_carries_user_id_and_role()
    {
        var result = await _auth.RegisterAsync(role: "Owner");

        var validation = await new JsonWebTokenHandler()
            .ValidateTokenAsync(result.Value.AccessToken, _auth.Jwt.ToValidationParameters());

        Assert.True(validation.IsValid);
        Assert.Equal(result.Value.User.Id, validation.Claims["sub"]);
        Assert.Contains("Owner", validation.ClaimsIdentity.FindAll("role").Select(c => c.Value));
        Assert.Equal(_auth.Clock.GetUtcNow().UtcDateTime.AddMinutes(15), result.Value.AccessTokenExpiresAt);
    }

    [Fact]
    public async Task Access_token_stops_being_valid_after_it_expires()
    {
        var result = await _auth.RegisterAsync();
        _auth.Clock.Advance(TimeSpan.FromMinutes(16));

        // The token handler checks the real clock, so this test builds a token that is already old.
        var expired = _auth.Jwt.ToValidationParameters();
        expired.LifetimeValidator = (_, expires, _, _) => expires > _auth.Clock.GetUtcNow().UtcDateTime;

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(result.Value.AccessToken, expired);

        Assert.False(validation.IsValid);
    }

    [Fact]
    public async Task Admin_cannot_be_chosen_while_registering()
    {
        var result = await _auth.RegisterAsync(role: "Admin");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error!.Kind);
        Assert.Equal("invalid_role", result.Error.Code);
    }

    [Fact]
    public async Task Same_email_cannot_register_twice_even_with_different_case()
    {
        await _auth.RegisterAsync("ali@example.com");

        var result = await _auth.RegisterAsync("ALI@Example.com");

        Assert.Equal(ErrorKind.Conflict, result.Error!.Kind);
        Assert.Equal("email_taken", result.Error.Code);
    }

    [Theory]
    [InlineData("short1", "PasswordTooShort")]
    [InlineData("nodigitshere", "PasswordRequiresDigit")]
    public async Task Weak_passwords_are_rejected(string password, string expectedCode)
    {
        var result = await _auth.RegisterAsync(password: password);

        Assert.Equal(ErrorKind.Validation, result.Error!.Kind);
        Assert.Equal(expectedCode, result.Error.Code);
    }

    [Fact]
    public async Task Login_works_with_the_right_password()
    {
        await _auth.RegisterAsync();

        var result = await _auth.LoginAsync();

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_give_the_same_answer()
    {
        await _auth.RegisterAsync();

        var wrongPassword = await _auth.LoginAsync(password: "Wrong1234");
        var unknownEmail = await _auth.LoginAsync(email: "nobody@example.com");

        Assert.Equal("invalid_credentials", wrongPassword.Error!.Code);
        Assert.Equal("invalid_credentials", unknownEmail.Error!.Code);
    }

    [Fact]
    public async Task Account_locks_after_five_wrong_passwords_even_for_the_right_one()
    {
        await _auth.RegisterAsync();

        for (var i = 0; i < 5; i++)
        {
            await _auth.LoginAsync(password: "Wrong1234");
        }

        var result = await _auth.LoginAsync();

        Assert.Equal(ErrorKind.Locked, result.Error!.Kind);
    }
}
