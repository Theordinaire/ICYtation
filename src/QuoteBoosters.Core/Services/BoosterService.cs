using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Drawing;
using QuoteBoosters.Core.Entities;
using QuoteBoosters.Core.Exceptions;

namespace QuoteBoosters.Core.Services;

public sealed record DrawnCard(Quote Quote, Rarity Rarity, bool IsNew, int QuantityOwned);

public sealed record BoosterOpeningResult(
    int OpeningId,
    BoosterType BoosterType,
    DateTimeOffset OpenedAt,
    int CoinsAfter,
    IReadOnlyList<DrawnCard> Cards);

public sealed class BoosterService(
    ICatalogRepository catalog,
    IUserRepository users,
    ICollectionRepository collection,
    IHistoryRepository history,
    IUnitOfWork unitOfWork,
    IRandomProvider random,
    TimeProvider clock)
{
    /// <summary>
    /// Ouvre un booster de façon atomique : vérification du solde, débit, tirage,
    /// mise à jour de la collection et historique dans une seule transaction.
    /// </summary>
    public async Task<BoosterOpeningResult> OpenAsync(int userId, int boosterTypeId, CancellationToken ct = default)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);

        var booster = await catalog.GetActiveBoosterTypeAsync(boosterTypeId, ct)
            ?? throw new NotFoundException($"Booster {boosterTypeId} introuvable ou inactif.");
        var user = await users.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Utilisateur introuvable.");

        if (user.Coins < booster.Price)
            throw new InsufficientCoinsException(booster.Price, user.Coins);

        var rarities = await catalog.GetRaritiesAsync(ct);
        var activeQuotes = await catalog.GetActiveQuotesAsync(ct);
        var drawn = new BoosterDrawer(random).Draw(rarities, activeQuotes, booster.CardCount);
        var rarityById = rarities.ToDictionary(r => r.Id);

        var now = clock.GetUtcNow();
        user.Coins -= booster.Price;

        var distinctIds = drawn.Select(q => q.Id).Distinct().ToList();
        var owned = (await collection.GetForQuotesAsync(userId, distinctIds, ct))
            .ToDictionary(uq => uq.QuoteId);

        var opening = new BoosterOpening
        {
            UserId = userId,
            BoosterTypeId = booster.Id,
            OpenedAt = now,
            PricePaid = booster.Price,
        };

        var cards = new List<DrawnCard>(drawn.Count);
        for (var position = 0; position < drawn.Count; position++)
        {
            var quote = drawn[position];
            var isNew = !owned.TryGetValue(quote.Id, out var entry);
            if (entry is null)
            {
                entry = new UserQuote { UserId = userId, QuoteId = quote.Id, Quantity = 1, FirstObtainedAt = now };
                collection.Add(entry);
                owned[quote.Id] = entry;
            }
            else
            {
                entry.Quantity++;
            }

            opening.Cards.Add(new BoosterOpeningCard { QuoteId = quote.Id, Position = position, WasNew = isNew });
            cards.Add(new DrawnCard(quote, rarityById[quote.RarityId], isNew, entry.Quantity));
        }

        history.Add(opening);
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new BoosterOpeningResult(opening.Id, booster, now, user.Coins, cards);
    }
}
