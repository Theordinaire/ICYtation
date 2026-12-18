using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Core.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
    void Add(User user);
}

public interface ICatalogRepository
{
    Task<IReadOnlyList<BoosterType>> GetActiveBoosterTypesAsync(CancellationToken ct = default);
    Task<BoosterType?> GetActiveBoosterTypeAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Rarity>> GetRaritiesAsync(CancellationToken ct = default);

    /// <summary>Citations actives, avec leur rareté chargée.</summary>
    Task<IReadOnlyList<Quote>> GetActiveQuotesAsync(CancellationToken ct = default);

    /// <summary>Une citation (active ou non), avec sa rareté chargée.</summary>
    Task<Quote?> GetQuoteAsync(int id, CancellationToken ct = default);
}

public interface ICollectionRepository
{
    /// <summary>Toute la collection d'un utilisateur, avec citations et raretés chargées.</summary>
    Task<IReadOnlyList<UserQuote>> GetByUserAsync(int userId, CancellationToken ct = default);
    Task<UserQuote?> GetAsync(int userId, int quoteId, CancellationToken ct = default);
    Task<IReadOnlyList<UserQuote>> GetForQuotesAsync(int userId, IReadOnlyCollection<int> quoteIds, CancellationToken ct = default);
    void Add(UserQuote userQuote);
}

public interface IHistoryRepository
{
    void Add(BoosterOpening opening);

    /// <summary>Ouvertures les plus récentes d'abord, avec type de booster et cartes (citation + rareté).</summary>
    Task<(IReadOnlyList<BoosterOpening> Items, int TotalCount)> GetPageAsync(int userId, int page, int pageSize, CancellationToken ct = default);
}
