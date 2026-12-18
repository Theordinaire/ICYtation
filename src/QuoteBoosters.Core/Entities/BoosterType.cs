namespace QuoteBoosters.Core.Entities;

public class BoosterType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Prix en pièces.</summary>
    public int Price { get; set; }

    public int CardCount { get; set; }
    public bool IsActive { get; set; } = true;
}
