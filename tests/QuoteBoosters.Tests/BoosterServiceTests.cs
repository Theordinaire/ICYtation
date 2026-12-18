using Microsoft.Extensions.Time.Testing;
using QuoteBoosters.Core.Exceptions;
using QuoteBoosters.Core.Services;
using QuoteBoosters.Tests.Fakes;

namespace QuoteBoosters.Tests;

public class BoosterServiceTests
{
    private readonly InMemoryStore _store = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private BoosterService CreateService(params int[] randomValues)
        => new(_store, _store, _store, _store, _store, new SequenceRandomProvider(randomValues), _clock);

    [Fact]
    public async Task Insufficient_balance_refuses_opening_and_debits_nothing()
    {
        var rarity = _store.AddRarity("Commune", 1);
        _store.AddQuote(rarity);
        var booster = _store.AddBooster(price: 100, cardCount: 5);
        var user = _store.AddUser(coins: 99);

        var ex = await Assert.ThrowsAsync<InsufficientCoinsException>(
            () => CreateService().OpenAsync(user.Id, booster.Id));

        Assert.Equal(100, ex.Required);
        Assert.Equal(99, ex.Available);
        Assert.Equal(99, user.Coins);
        Assert.Empty(_store.UserQuotes);
        Assert.Empty(_store.Openings);
        Assert.Equal(0, _store.SaveChangesCount);
    }

    [Fact]
    public async Task Opening_debits_price_updates_collection_and_records_history()
    {
        var rarity = _store.AddRarity("Commune", 1);
        var a = _store.AddQuote(rarity, "A");
        var b = _store.AddQuote(rarity, "B");
        var booster = _store.AddBooster(price: 100, cardCount: 3);
        var user = _store.AddUser(coins: 150);
        _store.Own(user, b, 1);

        // 3 cartes : (rareté 0, citation 0 = A), (0, 0 = A), (0, 1 = B)
        var result = await CreateService(0, 0, 0, 0, 0, 1).OpenAsync(user.Id, booster.Id);

        Assert.Equal(50, user.Coins);
        Assert.Equal(50, result.CoinsAfter);
        Assert.Equal(new[] { true, false, false }, result.Cards.Select(c => c.IsNew));
        Assert.Equal(2, _store.UserQuotes.Single(uq => uq.QuoteId == a.Id).Quantity);
        Assert.Equal(2, _store.UserQuotes.Single(uq => uq.QuoteId == b.Id).Quantity);

        var opening = Assert.Single(_store.Openings);
        Assert.Equal(_clock.GetUtcNow(), opening.OpenedAt);
        Assert.Equal(100, opening.PricePaid);
        Assert.Equal(new[] { a.Id, a.Id, b.Id }, opening.Cards.OrderBy(c => c.Position).Select(c => c.QuoteId));
    }

    [Fact]
    public async Task Unknown_booster_is_not_found()
    {
        var user = _store.AddUser(coins: 1000);
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().OpenAsync(user.Id, 9999));
    }

    [Fact]
    public async Task No_quote_available_rolls_back_and_debits_nothing()
    {
        _store.AddRarity("Commune", 10); // aucune citation
        var booster = _store.AddBooster(price: 100, cardCount: 5);
        var user = _store.AddUser(coins: 500);

        await Assert.ThrowsAsync<NoQuotesAvailableException>(() => CreateService().OpenAsync(user.Id, booster.Id));

        Assert.Equal(500, user.Coins);
        Assert.Empty(_store.Openings);
    }
}
