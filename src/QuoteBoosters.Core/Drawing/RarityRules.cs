using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Core.Drawing;

public static class RarityRules
{
    /// <summary>
    /// Une rareté est tirable si son poids est strictement positif et
    /// qu'elle contient au moins une citation active.
    /// </summary>
    public static bool IsDrawable(Rarity rarity, int activeQuoteCount)
        => rarity.DropWeight > 0 && activeQuoteCount > 0;
}
