namespace QuoteBoosters.Core.Entities;

/// <summary>Historique : une ouverture de booster.</summary>
public class BoosterOpening
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int BoosterTypeId { get; set; }
    public BoosterType? BoosterType { get; set; }
    public DateTimeOffset OpenedAt { get; set; }

    /// <summary>Prix payé au moment de l'ouverture (le prix du type peut changer ensuite).</summary>
    public int PricePaid { get; set; }

    public List<BoosterOpeningCard> Cards { get; set; } = new();
}
