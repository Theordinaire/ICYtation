using Microsoft.EntityFrameworkCore;
using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Entities;
using QuoteBoosters.Infrastructure.Persistence;

namespace QuoteBoosters.Infrastructure.Repositories;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default)
        => db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default)
        => db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default)
        => db.Users.AnyAsync(u => u.Username == username, ct);

    public void Add(User user) => db.Users.Add(user);
}

public sealed class CatalogRepository(AppDbContext db) : ICatalogRepository
{
    public async Task<IReadOnlyList<BoosterType>> GetActiveBoosterTypesAsync(CancellationToken ct = default)
        => await db.BoosterTypes.AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.Price).ThenBy(b => b.Id)
            .ToListAsync(ct);

    public Task<BoosterType?> GetActiveBoosterTypeAsync(int id, CancellationToken ct = default)
        => db.BoosterTypes.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id && b.IsActive, ct);

    public async Task<IReadOnlyList<Rarity>> GetRaritiesAsync(CancellationToken ct = default)
        => await db.Rarities.AsNoTracking()
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Quote>> GetActiveQuotesAsync(CancellationToken ct = default)
        => await db.Quotes.AsNoTracking()
            .Include(q => q.Rarity)
            .Where(q => q.IsActive)
            .OrderBy(q => q.Id)
            .ToListAsync(ct);

    public Task<Quote?> GetQuoteAsync(int id, CancellationToken ct = default)
        => db.Quotes.AsNoTracking().Include(q => q.Rarity).FirstOrDefaultAsync(q => q.Id == id, ct);
}

public sealed class CollectionRepository(AppDbContext db) : ICollectionRepository
{
    public async Task<IReadOnlyList<UserQuote>> GetByUserAsync(int userId, CancellationToken ct = default)
        => await db.UserQuotes.AsNoTracking()
            .Include(uq => uq.Quote!).ThenInclude(q => q.Rarity)
            .Where(uq => uq.UserId == userId)
            .ToListAsync(ct);

    public Task<UserQuote?> GetAsync(int userId, int quoteId, CancellationToken ct = default)
        => db.UserQuotes.FirstOrDefaultAsync(uq => uq.UserId == userId && uq.QuoteId == quoteId, ct);

    public async Task<IReadOnlyList<UserQuote>> GetForQuotesAsync(int userId, IReadOnlyCollection<int> quoteIds, CancellationToken ct = default)
        => await db.UserQuotes
            .Where(uq => uq.UserId == userId && quoteIds.Contains(uq.QuoteId))
            .ToListAsync(ct);

    public void Add(UserQuote userQuote) => db.UserQuotes.Add(userQuote);
}

public sealed class HistoryRepository(AppDbContext db) : IHistoryRepository
{
    public void Add(BoosterOpening opening) => db.BoosterOpenings.Add(opening);

    public async Task<(IReadOnlyList<BoosterOpening> Items, int TotalCount)> GetPageAsync(
        int userId, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.BoosterOpenings.AsNoTracking().Where(o => o.UserId == userId);
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(o => o.OpenedAt).ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(o => o.BoosterType)
            .Include(o => o.Cards.OrderBy(c => c.Position))
                .ThenInclude(c => c.Quote!).ThenInclude(q => q.Rarity)
            .AsSplitQuery()
            .ToListAsync(ct);
        return (items, total);
    }
}
