namespace QuoteBoosters.Core.Entities;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int Coins { get; set; }
    public DateTimeOffset? LastDailyRewardAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public List<UserQuote> Collection { get; set; } = new();
}
