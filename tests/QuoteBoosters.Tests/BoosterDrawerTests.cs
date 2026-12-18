using QuoteBoosters.Core.Drawing;
using QuoteBoosters.Core.Entities;
using QuoteBoosters.Core.Exceptions;
using QuoteBoosters.Tests.Fakes;

namespace QuoteBoosters.Tests;

public class BoosterDrawerTests
{
    private readonly InMemoryStore _store = new();
    private readonly Rarity _common, _uncommon, _rare, _epic, _legendary;

    public BoosterDrawerTests()
    {
        _common = _store.AddRarity("Commune", 60, sortOrder: 1);
        _uncommon = _store.AddRarity("Peu commune", 25, sortOrder: 2);
        _rare = _store.AddRarity("Rare", 10, sortOrder: 3);
        _epic = _store.AddRarity("Épique", 4, sortOrder: 4);
        _legendary = _store.AddRarity("Légendaire", 1, sortOrder: 5);
        foreach (var r in _store.Rarities)
        {
            _store.AddQuote(r, $"{r.Name} A");
            _store.AddQuote(r, $"{r.Name} B");
        }
    }

    [Theory]
    [InlineData(0, "Commune")]
    [InlineData(59, "Commune")]
    [InlineData(60, "Peu commune")]
    [InlineData(84, "Peu commune")]
    [InlineData(85, "Rare")]
    [InlineData(94, "Rare")]
    [InlineData(95, "Épique")]
    [InlineData(98, "Épique")]
    [InlineData(99, "Légendaire")]
    public void DrawRarity_maps_each_roll_to_the_weighted_interval(int roll, string expected)
    {
        var random = new SequenceRandomProvider(roll);
        var rarity = new BoosterDrawer(random).DrawRarity(_store.Rarities, _store.Quotes);

        Assert.Equal(expected, rarity.Name);
        Assert.Equal(100, random.RequestedMaxValues.Single()); // somme des poids
    }

    [Fact]
    public void Draw_picks_rarity_then_uniform_quote_within_that_rarity()
    {
        // carte 1 : rareté roll 99 -> Légendaire, citation index 1 -> "Légendaire B"
        // carte 2 : rareté roll 0  -> Commune,    citation index 0 -> "Commune A"
        var random = new SequenceRandomProvider(99, 1, 0, 0);
        var cards = new BoosterDrawer(random).Draw(_store.Rarities, _store.Quotes, cardCount: 2);

        Assert.Equal(new[] { "Légendaire B", "Commune A" }, cards.Select(c => c.Text));
        Assert.Equal(new[] { 100, 2, 100, 2 }, random.RequestedMaxValues);
    }

    [Fact]
    public void Weighted_distribution_matches_drop_weights_over_many_draws()
    {
        const int draws = 200_000;
        const double tolerance = 0.5; // points de pourcentage
        var drawer = new BoosterDrawer(new SeededRandomProvider(12345));

        var counts = new Dictionary<string, int>();
        for (var i = 0; i < draws; i++)
        {
            var name = drawer.DrawRarity(_store.Rarities, _store.Quotes).Name;
            counts[name] = counts.GetValueOrDefault(name) + 1;
        }

        foreach (var rarity in _store.Rarities)
        {
            var observed = counts.GetValueOrDefault(rarity.Name) * 100.0 / draws;
            Assert.InRange(observed, rarity.DropWeight - tolerance, rarity.DropWeight + tolerance);
        }
    }

    [Fact]
    public void Rarity_without_active_quote_is_excluded_from_the_draw()
    {
        // Les citations légendaires sont désactivées : la rareté ne doit jamais sortir.
        foreach (var q in _store.Quotes.Where(q => q.RarityId == _legendary.Id)) q.IsActive = false;

        var random = new SequenceRandomProvider(98);
        var rarity = new BoosterDrawer(random).DrawRarity(_store.Rarities, _store.Quotes);

        Assert.Equal(99, random.RequestedMaxValues.Single()); // 100 - poids légendaire
        Assert.Equal("Épique", rarity.Name);

        var drawer = new BoosterDrawer(new SeededRandomProvider(7));
        var cards = drawer.Draw(_store.Rarities, _store.Quotes, 5_000);
        Assert.DoesNotContain(cards, c => c.RarityId == _legendary.Id);
    }

    [Fact]
    public void Rarity_with_no_quote_at_all_gets_zero_percent_and_others_are_rescaled()
    {
        var empty = _store.AddRarity("Mythique", 100, sortOrder: 6); // aucune citation

        var rates = DropRateCalculator.Compute(_store.Rarities, _store.Quotes);

        var mythic = rates.Single(r => r.Rarity.Id == empty.Id);
        Assert.False(mythic.IsDrawable);
        Assert.Equal(0, mythic.Percentage);
        Assert.Equal(60, rates.Single(r => r.Rarity.Id == _common.Id).Percentage, precision: 6);
        Assert.Equal(100, rates.Sum(r => r.Percentage), precision: 6);
    }

    [Fact]
    public void Drop_rates_are_rescaled_when_a_rarity_is_excluded()
    {
        foreach (var q in _store.Quotes.Where(q => q.RarityId == _common.Id)) q.IsActive = false;

        var rates = DropRateCalculator.Compute(_store.Rarities, _store.Quotes);

        Assert.Equal(0, rates.Single(r => r.Rarity.Id == _common.Id).Percentage);
        Assert.Equal(25 * 100.0 / 40, rates.Single(r => r.Rarity.Id == _uncommon.Id).Percentage, precision: 6);
        Assert.Equal(100, rates.Sum(r => r.Percentage), precision: 6);
    }

    [Fact]
    public void Draw_throws_when_no_rarity_is_drawable()
    {
        foreach (var q in _store.Quotes) q.IsActive = false;

        Assert.Throws<NoQuotesAvailableException>(
            () => new BoosterDrawer(new SequenceRandomProvider()).Draw(_store.Rarities, _store.Quotes, 5));
    }

    [Fact]
    public void Rarity_with_zero_weight_is_never_drawn()
    {
        _rare.DropWeight = 0;
        _epic.DropWeight = 0;
        _legendary.DropWeight = 0;

        var random = new SequenceRandomProvider(84);
        Assert.Equal("Peu commune", new BoosterDrawer(random).DrawRarity(_store.Rarities, _store.Quotes).Name);
        Assert.Equal(85, random.RequestedMaxValues.Single());
    }
}
