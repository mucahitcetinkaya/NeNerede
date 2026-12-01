using Microsoft.EntityFrameworkCore;
using NeNerede.Application.Auth;
using NeNerede.Infrastructure.Identity;

namespace NeNerede.UnitTests.Auth;

public class RefreshTokenTests : IDisposable
{
    private readonly AuthHarness _auth = new();

    public void Dispose() => _auth.Dispose();

    [Fact]
    public async Task Refresh_returns_a_new_pair_and_the_old_refresh_token_is_retired()
    {
        var first = (await _auth.RegisterAsync()).Value;

        var second = await _auth.RefreshAsync(first.RefreshToken);

        Assert.True(second.IsSuccess);
        Assert.NotEqual(first.RefreshToken, second.Value.RefreshToken);
        Assert.NotEqual(first.AccessToken, second.Value.AccessToken);
    }

    [Fact]
    public async Task Refresh_tokens_can_be_chained()
    {
        var first = (await _auth.RegisterAsync()).Value;
        var second = (await _auth.RefreshAsync(first.RefreshToken)).Value;

        var third = await _auth.RefreshAsync(second.RefreshToken);

        Assert.True(third.IsSuccess);
    }

    [Fact]
    public async Task Using_an_old_refresh_token_again_ends_every_session_of_that_user()
    {
        var first = (await _auth.RegisterAsync()).Value;
        var second = (await _auth.RefreshAsync(first.RefreshToken)).Value;

        // The first token was already traded in. Someone is replaying it.
        var replay = await _auth.RefreshAsync(first.RefreshToken);
        var legitimateClient = await _auth.RefreshAsync(second.RefreshToken);

        Assert.Equal("invalid_refresh_token", replay.Error!.Code);
        Assert.False(legitimateClient.IsSuccess);
    }

    [Fact]
    public async Task Refresh_token_expires_after_thirty_days()
    {
        var first = (await _auth.RegisterAsync()).Value;
        _auth.Clock.Advance(TimeSpan.FromDays(31));

        var result = await _auth.RefreshAsync(first.RefreshToken);

        Assert.Equal("invalid_refresh_token", result.Error!.Code);
    }

    [Fact]
    public async Task Unknown_refresh_token_is_rejected()
    {
        var result = await _auth.RefreshAsync("not-a-real-token");

        Assert.Equal("invalid_refresh_token", result.Error!.Code);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token_and_can_be_repeated()
    {
        var first = (await _auth.RegisterAsync()).Value;

        await _auth.RunAsync(async auth => { await auth.LogoutAsync(new LogoutRequest(first.RefreshToken)); return 0; });
        await _auth.RunAsync(async auth => { await auth.LogoutAsync(new LogoutRequest(first.RefreshToken)); return 0; });
        var result = await _auth.RefreshAsync(first.RefreshToken);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Only_a_hash_of_the_refresh_token_is_stored()
    {
        var first = (await _auth.RegisterAsync()).Value;

        var stored = await _auth.WithDbAsync(db => db.RefreshTokens.ToListAsync());

        var row = Assert.Single(stored);
        Assert.NotEqual(first.RefreshToken, row.TokenHash);
        Assert.Equal(64, row.TokenHash.Length);
    }
}
