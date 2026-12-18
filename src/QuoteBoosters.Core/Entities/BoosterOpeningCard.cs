namespace QuoteBoosters.Core.Entities;

/// <summary>Une carte obtenue lors d'une ouverture de booster.</summary>
public class BoosterOpeningCard
{
    public int Id { get; set; }
    public int BoosterOpeningId { get; set; }
    public BoosterOpening? BoosterOpening { get; set; }
    public int QuoteId { get; set; }
    public Quote? Quote { get; set; }

    /// <summary>Position de la carte dans le booster (0, 1, 2…).</summary>
    public int Position { get; set; }

    /// <summary>Vrai si la citation n'était pas encore possédée.</summary>
    public bool WasNew { get; set; }
}
