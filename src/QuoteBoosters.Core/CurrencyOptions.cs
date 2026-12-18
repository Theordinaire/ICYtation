namespace QuoteBoosters.Core;

/// <summary>Réglages de la monnaie (section "Currency" de appsettings.json).</summary>
public sealed class CurrencyOptions
{
    public const string SectionName = "Currency";

    /// <summary>Solde de départ d'un nouveau compte.</summary>
    public int StartingCoins { get; set; } = 500;

    /// <summary>Pièces offertes par la récompense quotidienne.</summary>
    public int DailyReward { get; set; } = 100;

    /// <summary>Délai minimal entre deux récompenses quotidiennes.</summary>
    public double DailyRewardCooldownHours { get; set; } = 24;

    public TimeSpan DailyRewardCooldown => TimeSpan.FromHours(DailyRewardCooldownHours);
}
