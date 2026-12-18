namespace QuoteBoosters.Core.Entities;

public class Quote
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int RarityId { get; set; }
    public Rarity? Rarity { get; set; }
    public bool IsActive { get; set; } = true;
}
