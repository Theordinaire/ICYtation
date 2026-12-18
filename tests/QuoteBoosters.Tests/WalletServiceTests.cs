using Microsoft.Extensions.Time.Testing;
using QuoteBoosters.Core;
using QuoteBoosters.Core.Exceptions;
using QuoteBoosters.Core.Services;
using QuoteBoosters.Tests.Fakes;

namespace QuoteBoosters.Tests;

public class WalletServiceTests
{
    private readonly InMemoryStore _store = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 3, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly CurrencyOptions _options = new() { DailyReward = 100, DailyRewardCooldownHours = 24 };
    private WalletService Service => new(_store, _store, _options, _clock);

    [Fact]
    public async Task First_daily_reward_is_granted()
    {
        var user = _store.AddUser(coins: 500);

        var result = await Service.ClaimDailyRewardAsync(user.Id);

        Assert.Equal(600, user.Coins);
        Assert.Equal(_clock.GetUtcNow(), user.LastDailyRewardAt);
        Assert.Equal(_clock.GetUtcNow().AddHours(24), result.NextAvailableAt);
    }

    [Fact]
    public async Task Daily_reward_is_refused_before_24_hours()
    {
        var user = _store.AddUser(coins: 500);
        await Service.ClaimDailyRewardAsync(user.Id);

        _clock.Advance(TimeSpan.FromHours(23) + TimeSpan.FromMinutes(59));

        var ex = await Assert.ThrowsAsync<DailyRewardNotAvailableException>(() => Service.ClaimDailyRewardAsync(user.Id));
        Assert.Equal(600, user.Coins);
        Assert.Equal(new DateTimeOffset(2026, 3, 11, 8, 0, 0, TimeSpan.Zero), ex.NextAvailableAt);
        Assert.False(Service.CanClaimDailyReward(user));
    }

    [Fact]
    public async Task Daily_reward_is_granted_again_after_24_hours()
    {
        var user = _store.AddUser(coins: 500);
        await Service.ClaimDailyRewardAsync(user.Id);

        _clock.Advance(TimeSpan.FromHours(24));

        Assert.True(Service.CanClaimDailyReward(user));
        await Service.ClaimDailyRewardAsync(user.Id);
        Assert.Equal(700, user.Coins);
    }

    [Fact]
    public async Task Registration_uses_configured_starting_balance()
    {
        var auth = new AuthService(_store, _store, new PlainHasher(), new CurrencyOptions { StartingCoins = 500 }, _clock);

        var user = await auth.RegisterAsync("  theo  ", "secret123");

        Assert.Equal("theo", user.Username);
        Assert.Equal(500, user.Coins);
        Assert.Equal(_clock.GetUtcNow(), user.CreatedAt);
        await Assert.ThrowsAsync<UsernameTakenException>(() => auth.RegisterAsync("theo", "autre-mdp"));
    }

    private sealed class PlainHasher : QuoteBoosters.Core.Abstractions.IPasswordHasher
    {
        public string Hash(string password) => "h:" + password;
        public bool Verify(string password, string hash) => hash == "h:" + password;
    }
}
