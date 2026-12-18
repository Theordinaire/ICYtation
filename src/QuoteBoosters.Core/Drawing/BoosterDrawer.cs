using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Entities;
using QuoteBoosters.Core.Exceptions;

namespace QuoteBoosters.Core.Drawing;

/// <summary>
/// Tirage des cartes : pour chaque carte, une rareté est tirée de façon pondérée
/// (DropWeight) parmi les raretés tirables, puis une citation active de cette
/// rareté est tirée uniformément.
/// </summary>
public sealed class BoosterDrawer(IRandomProvider random)
{
    public IReadOnlyList<Quote> Draw(IEnumerable<Rarity> rarities, IEnumerable<Quote> activeQuotes, int cardCount)
    {
        if (cardCount <= 0) throw new ArgumentOutOfRangeException(nameof(cardCount));

        var pools = BuildPools(rarities, activeQuotes);
        var cards = new List<Quote>(cardCount);
        for (var i = 0; i < cardCount; i++)
        {
            var pool = PickPool(pools);
            cards.Add(pool.Quotes[random.Next(pool.Quotes.Count)]);
        }
        return cards;
    }

    /// <summary>Tire uniquement une rareté (utile pour les tests de distribution).</summary>
    public Rarity DrawRarity(IEnumerable<Rarity> rarities, IEnumerable<Quote> activeQuotes)
        => PickPool(BuildPools(rarities, activeQuotes)).Rarity;

    private sealed record Pool(Rarity Rarity, IReadOnlyList<Quote> Quotes);

    private static IReadOnlyList<Pool> BuildPools(IEnumerable<Rarity> rarities, IEnumerable<Quote> activeQuotes)
    {
        var quotesByRarity = activeQuotes
            .Where(q => q.IsActive)
            .GroupBy(q => q.RarityId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Quote>)g.OrderBy(q => q.Id).ToList());

        var pools = rarities
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id) // ordre stable => tirage reproductible
            .Select(r => new Pool(r, quotesByRarity.GetValueOrDefault(r.Id) ?? Array.Empty<Quote>()))
            .Where(p => RarityRules.IsDrawable(p.Rarity, p.Quotes.Count))
            .ToList();

        if (pools.Count == 0) throw new NoQuotesAvailableException();
        return pools;
    }

    private Pool PickPool(IReadOnlyList<Pool> pools)
    {
        var total = pools.Sum(p => (long)p.Rarity.DropWeight);
        if (total > int.MaxValue) throw new InvalidOperationException("La somme des poids de rareté est trop grande.");

        var roll = random.Next((int)total);
        foreach (var pool in pools)
        {
            if (roll < pool.Rarity.DropWeight) return pool;
            roll -= pool.Rarity.DropWeight;
        }
        throw new InvalidOperationException($"Valeur aléatoire hors limites : {roll}.");
    }
}
