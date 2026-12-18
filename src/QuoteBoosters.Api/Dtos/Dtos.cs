using System.ComponentModel.DataAnnotations;
using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Api.Dtos;

public sealed record RegisterRequest([Required] string Username, [Required] string Password);

public sealed record LoginRequest([Required] string Username, [Required] string Password);

public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAt, int UserId, string Username);

public sealed record MeResponse(
    int Id,
    string Username,
    int Coins,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastDailyRewardAt,
    DateTimeOffset? NextDailyRewardAt,
    bool CanClaimDailyReward,
    int DailyRewardAmount);

public sealed record DailyRewardResponse(int Reward, int Coins, DateTimeOffset NextDailyRewardAt);

public sealed record RarityDto(int Id, string Name, string ColorHex, int SortOrder)
{
    public static RarityDto From(Rarity r) => new(r.Id, r.Name, r.ColorHex, r.SortOrder);
}

public sealed record BoosterTypeDto(int Id, string Name, int Price, int CardCount)
{
    public static BoosterTypeDto From(BoosterType b) => new(b.Id, b.Name, b.Price, b.CardCount);
}

public sealed record CardDto(int QuoteId, string Text, string Author, RarityDto Rarity, bool IsNew, int Quantity);

public sealed record OpenBoosterResponse(
    int OpeningId,
    BoosterTypeDto Booster,
    DateTimeOffset OpenedAt,
    int Coins,
    IReadOnlyList<CardDto> Cards);

public sealed record RarityProgressDto(int Id, string Name, string ColorHex, int SortOrder, int SellValue, int Owned, int Total);

public sealed record CollectionQuoteDto(
    int QuoteId,
    string Text,
    string Author,
    int RarityId,
    bool IsActive,
    int Quantity,
    bool Owned,
    int Duplicates,
    DateTimeOffset? FirstObtainedAt);

public sealed record CollectionResponse(
    int OwnedCount,
    int TotalCount,
    IReadOnlyList<RarityProgressDto> Rarities,
    IReadOnlyList<CollectionQuoteDto> Quotes);

public sealed record SellResponse(int QuoteId, int SoldQuantity, int CoinsEarned, int RemainingQuantity, int Coins);

public sealed record DropRateDto(
    int Id,
    string Name,
    string ColorHex,
    int SortOrder,
    int DropWeight,
    int ActiveQuoteCount,
    bool IsDrawable,
    double Percentage);

public sealed record HistoryCardDto(int QuoteId, string Text, string Author, RarityDto Rarity, bool WasNew);

public sealed record HistoryItemDto(
    int Id,
    int BoosterTypeId,
    string BoosterName,
    int PricePaid,
    DateTimeOffset OpenedAt,
    IReadOnlyList<HistoryCardDto> Cards);

public sealed record HistoryPageResponse(int Page, int PageSize, int TotalCount, int TotalPages, IReadOnlyList<HistoryItemDto> Items);
