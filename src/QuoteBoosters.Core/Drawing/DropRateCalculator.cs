using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Core.Drawing;

public sealed record DropRate(Rarity Rarity, int ActiveQuoteCount, bool IsDrawable, double Percentage);

public static class DropRateCalculator
{
    /// <summary>
    /// Pourcentage réel de chaque rareté : poids / somme des poids des raretés tirables.
    /// Une rareté sans citation active (ou de poids 0) a 0 %.
    /// </summary>
    public static IReadOnlyList<DropRate> Compute(IEnumerable<Rarity> rarities, IEnumerable<Quote> activeQuotes)
    {
        var counts = activeQuotes.Where(q => q.IsActive)
            .GroupBy(q => q.RarityId)
            .ToDictionary(g => g.Key, g => g.Count());

        var rows = rarities
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
            .Select(r =>
            {
                var count = counts.GetValueOrDefault(r.Id);
                return (Rarity: r, Count: count, Drawable: RarityRules.IsDrawable(r, count));
            })
            .ToList();

        double total = rows.Where(x => x.Drawable).Sum(x => (double)x.Rarity.DropWeight);
        return rows
            .Select(x => new DropRate(
                x.Rarity,
                x.Count,
                x.Drawable,
                x.Drawable && total > 0 ? x.Rarity.DropWeight * 100.0 / total : 0))
            .ToList();
    }
}
