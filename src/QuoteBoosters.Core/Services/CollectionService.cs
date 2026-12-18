using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Entities;
using QuoteBoosters.Core.Exceptions;

namespace QuoteBoosters.Core.Services;

public sealed record CollectionEntry(Quote Quote, Rarity Rarity, int Quantity, DateTimeOffset? FirstObtainedAt);

public sealed record RarityProgress(Rarity Rarity, int Owned, int Total);

public sealed record CollectionView(IReadOnlyList<CollectionEntry> Entries, IReadOnlyList<RarityProgress> Progress);

public sealed record SellResult(int QuoteId, int SoldQuantity, int CoinsEarned, int RemainingQuantity, int Coins);

public sealed class CollectionService(
    ICatalogRepository catalog,
    ICollectionRepository collection,
    IUserRepository users,
    IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Toutes les citations actives (possédées ou non) + les citations désactivées
    /// encore possédées. La progression ne compte que les citations actives.
    /// </summary>
    public async Task<CollectionView> GetAsync(int userId, CancellationToken ct = default)
    {
        var rarities = await catalog.GetRaritiesAsync(ct);
        var active = await catalog.GetActiveQuotesAsync(ct);
        var mine = (await collection.GetByUserAsync(userId, ct)).ToDictionary(uq => uq.QuoteId);
        var rarityById = rarities.ToDictionary(r => r.Id);

        var quotes = active.Concat(mine.Values.Select(uq => uq.Quote!).Where(q => !q.IsActive));
        var entries = quotes
            .Where(q => rarityById.ContainsKey(q.RarityId))
            .Select(q =>
            {
                mine.TryGetValue(q.Id, out var uq);
                return new CollectionEntry(q, rarityById[q.RarityId], uq?.Quantity ?? 0, uq?.FirstObtainedAt);
            })
            .OrderBy(e => e.Rarity.SortOrder).ThenBy(e => e.Rarity.Id).ThenBy(e => e.Quote.Id)
            .ToList();

        var progress = rarities
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
            .Select(r =>
            {
                var activeOfRarity = entries.Where(e => e.Rarity.Id == r.Id && e.Quote.IsActive).ToList();
                return new RarityProgress(r, activeOfRarity.Count(e => e.Quantity > 0), activeOfRarity.Count);
            })
            .ToList();

        return new CollectionView(entries, progress);
    }

    /// <summary>Revend des doublons : il reste toujours au moins un exemplaire.</summary>
    public async Task<SellResult> SellDuplicatesAsync(int userId, int quoteId, int quantity, CancellationToken ct = default)
    {
        if (quantity < 1)
            throw new InvalidSellQuantityException("La quantité à revendre doit être d'au moins 1.");

        var entry = await collection.GetAsync(userId, quoteId, ct)
            ?? throw new NotFoundException($"Vous ne possédez pas la citation {quoteId}.");

        var duplicates = entry.Quantity - 1;
        if (quantity > duplicates)
            throw new InvalidSellQuantityException(
                $"Vous ne pouvez revendre que vos doublons : {duplicates} disponible(s), {quantity} demandé(s).");

        var quote = await catalog.GetQuoteAsync(quoteId, ct)
            ?? throw new NotFoundException($"Citation {quoteId} introuvable.");
        var user = await users.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Utilisateur introuvable.");

        var earned = quote.Rarity!.SellValue * quantity;
        entry.Quantity -= quantity;
        user.Coins += earned;
        await unitOfWork.SaveChangesAsync(ct);

        return new SellResult(quoteId, quantity, earned, entry.Quantity, user.Coins);
    }
}
