namespace QuoteBoosters.Core.Entities;

/// <summary>Rareté d'une citation, entièrement configurable en base.</summary>
public class Rarity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Couleur d'affichage, ex. "#FFD700".</summary>
    public string ColorHex { get; set; } = "#FFFFFF";

    /// <summary>Poids relatif pour le tirage (0 = jamais tirée).</summary>
    public int DropWeight { get; set; }

    public int SortOrder { get; set; }

    /// <summary>Pièces gagnées pour chaque doublon revendu.</summary>
    public int SellValue { get; set; }

    public List<Quote> Quotes { get; set; } = new();
}
