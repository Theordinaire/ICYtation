using QuoteBoosters.Core.Exceptions;
using QuoteBoosters.Core.Services;
using QuoteBoosters.Tests.Fakes;

namespace QuoteBoosters.Tests;

public class CollectionServiceTests
{
    private readonly InMemoryStore _store = new();
    private CollectionService Service => new(_store, _store, _store, _store);

    [Fact]
    public async Task Selling_duplicates_credits_sell_value_times_quantity()
    {
        var rare = _store.AddRarity("Rare", 10, sellValue: 25);
        var quote = _store.AddQuote(rare);
        var user = _store.AddUser(coins: 0);
        var entry = _store.Own(user, quote, 4);

        var result = await Service.SellDuplicatesAsync(user.Id, quote.Id, 3);

        Assert.Equal(1, entry.Quantity);
        Assert.Equal(75, user.Coins);
        Assert.Equal(75, result.CoinsEarned);
        Assert.Equal(1, result.RemainingQuantity);
    }

    [Theory]
    [InlineData(1, 1)] // un seul exemplaire : rien à revendre
    [InlineData(3, 3)] // revendre tout ferait tomber à 0
    [InlineData(3, 5)]
    public async Task Selling_can_never_go_below_one_copy(int owned, int toSell)
    {
        var rarity = _store.AddRarity("Commune", 60, sellValue: 5);
        var quote = _store.AddQuote(rarity);
        var user = _store.AddUser(coins: 10);
        var entry = _store.Own(user, quote, owned);

        await Assert.ThrowsAsync<InvalidSellQuantityException>(() => Service.SellDuplicatesAsync(user.Id, quote.Id, toSell));

        Assert.Equal(owned, entry.Quantity);
        Assert.Equal(10, user.Coins);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task Selling_zero_or_negative_quantity_is_rejected(int toSell)
    {
        var rarity = _store.AddRarity("Commune", 60, sellValue: 5);
        var quote = _store.AddQuote(rarity);
        var user = _store.AddUser(coins: 10);
        _store.Own(user, quote, 5);

        await Assert.ThrowsAsync<InvalidSellQuantityException>(() => Service.SellDuplicatesAsync(user.Id, quote.Id, toSell));
        Assert.Equal(10, user.Coins);
    }

    [Fact]
    public async Task Selling_a_quote_not_owned_is_not_found()
    {
        var rarity = _store.AddRarity("Commune", 60, sellValue: 5);
        var quote = _store.AddQuote(rarity);
        var user = _store.AddUser(coins: 10);

        await Assert.ThrowsAsync<NotFoundException>(() => Service.SellDuplicatesAsync(user.Id, quote.Id, 1));
    }

    [Fact]
    public async Task Collection_progress_counts_owned_active_quotes_per_rarity()
    {
        var common = _store.AddRarity("Commune", 60, sortOrder: 1);
        var rare = _store.AddRarity("Rare", 10, sortOrder: 2);
        var c1 = _store.AddQuote(common);
        _store.AddQuote(common);
        _store.AddQuote(rare);
        var user = _store.AddUser(coins: 0);
        _store.Own(user, c1, 2);

        var view = await Service.GetAsync(user.Id);

        Assert.Equal(3, view.Entries.Count);
        var commonProgress = view.Progress.Single(p => p.Rarity.Id == common.Id);
        Assert.Equal((1, 2), (commonProgress.Owned, commonProgress.Total));
        var rareProgress = view.Progress.Single(p => p.Rarity.Id == rare.Id);
        Assert.Equal((0, 1), (rareProgress.Owned, rareProgress.Total));
    }
}
