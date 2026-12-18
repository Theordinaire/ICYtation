namespace QuoteBoosters.Core.Entities;

/// <summary>Une citation de la collection d'un utilisateur (clé composite UserId + QuoteId).</summary>
public class UserQuote
{
    public int UserId { get; set; }
    public User? User { get; set; }

    public int QuoteId { get; set; }
    public Quote? Quote { get; set; }

    public int Quantity { get; set; }
    public DateTimeOffset FirstObtainedAt { get; set; }
}
