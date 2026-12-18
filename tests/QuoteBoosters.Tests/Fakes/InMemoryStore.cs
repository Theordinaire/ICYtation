using QuoteBoosters.Core.Abstractions;
using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Tests.Fakes;

/// <summary>
/// Faux stockage en mémoire implémentant les repositories et l'unité de travail.
/// Les modifications sont « validées » par SaveChanges ; une transaction non commitée
/// restaure l'état des utilisateurs et de la collection (simulation de rollback).
/// </summary>
public sealed class InMemoryStore :
    IUserRepository, ICatalogRepository, ICollectionRepository, IHistoryRepository, IUnitOfWork
{
    public List<Rarity> Rarities { get; } = new();
    public List<Quote> Quotes { get; } = new();
    public List<BoosterType> BoosterTypes { get; } = new();
    public List<User> Users { get; } = new();
    public List<UserQuote> UserQuotes { get; } = new();
    public List<BoosterOpening> Openings { get; } = new();
    public int SaveChangesCount { get; private set; }

    private readonly List<User> _pendingUsers = new();
    private readonly List<UserQuote> _pendingUserQuotes = new();
    private readonly List<BoosterOpening> _pendingOpenings = new();
    private int _nextId = 1;

    // ----- Données de test -----
    public Rarity AddRarity(string name, int weight, int sellValue = 0, int sortOrder = 0)
    {
        var r = new Rarity { Id = _nextId++, Name = name, DropWeight = weight, SellValue = sellValue, SortOrder = sortOrder, ColorHex = "#000000" };
        Rarities.Add(r);
        return r;
    }

    public Quote AddQuote(Rarity rarity, string text = "Texte", bool isActive = true)
    {
        var q = new Quote { Id = _nextId++, Text = text, Author = "Auteur", RarityId = rarity.Id, Rarity = rarity, IsActive = isActive };
        Quotes.Add(q);
        rarity.Quotes.Add(q);
        return q;
    }

    public BoosterType AddBooster(int price, int cardCount)
    {
        var b = new BoosterType { Id = _nextId++, Name = $"Booster {price}", Price = price, CardCount = cardCount };
        BoosterTypes.Add(b);
        return b;
    }

    public User AddUser(int coins)
    {
        var u = new User { Id = _nextId++, Username = $"user{_nextId}", PasswordHash = "x", Coins = coins };
        Users.Add(u);
        return u;
    }

    public UserQuote Own(User user, Quote quote, int quantity)
    {
        var uq = new UserQuote { UserId = user.Id, QuoteId = quote.Id, Quote = quote, Quantity = quantity };
        UserQuotes.Add(uq);
        return uq;
    }

    // ----- IUserRepository -----
    Task<User?> IUserRepository.GetByIdAsync(int id, CancellationToken ct) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
    Task<User?> IUserRepository.GetByUsernameAsync(string username, CancellationToken ct) => Task.FromResult(Users.FirstOrDefault(u => u.Username == username));
    Task<bool> IUserRepository.UsernameExistsAsync(string username, CancellationToken ct) => Task.FromResult(Users.Any(u => u.Username == username));
    void IUserRepository.Add(User user) => _pendingUsers.Add(user);

    // ----- ICatalogRepository -----
    Task<IReadOnlyList<BoosterType>> ICatalogRepository.GetActiveBoosterTypesAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<BoosterType>>(BoosterTypes.Where(b => b.IsActive).ToList());
    Task<BoosterType?> ICatalogRepository.GetActiveBoosterTypeAsync(int id, CancellationToken ct)
        => Task.FromResult(BoosterTypes.FirstOrDefault(b => b.Id == id && b.IsActive));
    Task<IReadOnlyList<Rarity>> ICatalogRepository.GetRaritiesAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<Rarity>>(Rarities.ToList());
    Task<IReadOnlyList<Quote>> ICatalogRepository.GetActiveQuotesAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<Quote>>(Quotes.Where(q => q.IsActive).ToList());
    Task<Quote?> ICatalogRepository.GetQuoteAsync(int id, CancellationToken ct)
        => Task.FromResult(Quotes.FirstOrDefault(q => q.Id == id));

    // ----- ICollectionRepository -----
    Task<IReadOnlyList<UserQuote>> ICollectionRepository.GetByUserAsync(int userId, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<UserQuote>>(UserQuotes.Where(uq => uq.UserId == userId).ToList());
    Task<UserQuote?> ICollectionRepository.GetAsync(int userId, int quoteId, CancellationToken ct)
        => Task.FromResult(UserQuotes.FirstOrDefault(uq => uq.UserId == userId && uq.QuoteId == quoteId));
    Task<IReadOnlyList<UserQuote>> ICollectionRepository.GetForQuotesAsync(int userId, IReadOnlyCollection<int> quoteIds, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<UserQuote>>(UserQuotes.Where(uq => uq.UserId == userId && quoteIds.Contains(uq.QuoteId)).ToList());
    void ICollectionRepository.Add(UserQuote userQuote) => _pendingUserQuotes.Add(userQuote);

    // ----- IHistoryRepository -----
    void IHistoryRepository.Add(BoosterOpening opening) => _pendingOpenings.Add(opening);
    Task<(IReadOnlyList<BoosterOpening> Items, int TotalCount)> IHistoryRepository.GetPageAsync(int userId, int page, int pageSize, CancellationToken ct)
    {
        var all = Openings.Where(o => o.UserId == userId).OrderByDescending(o => o.OpenedAt).ToList();
        return Task.FromResult<(IReadOnlyList<BoosterOpening>, int)>((all.Skip((page - 1) * pageSize).Take(pageSize).ToList(), all.Count));
    }

    // ----- IUnitOfWork -----
    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var u in _pendingUsers) { u.Id = _nextId++; Users.Add(u); }
        UserQuotes.AddRange(_pendingUserQuotes);
        foreach (var o in _pendingOpenings) { o.Id = _nextId++; Openings.Add(o); }
        _pendingUsers.Clear();
        _pendingUserQuotes.Clear();
        _pendingOpenings.Clear();
        SaveChangesCount++;
        return Task.CompletedTask;
    }

    public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken ct = default)
        => Task.FromResult<IUnitOfWorkTransaction>(new Transaction(this));

    private sealed class Transaction : IUnitOfWorkTransaction
    {
        private readonly InMemoryStore _store;
        private readonly Dictionary<User, int> _coins;
        private readonly Dictionary<UserQuote, int> _quantities;
        private readonly int _userQuoteCount;
        private readonly int _openingCount;
        private bool _committed;

        public Transaction(InMemoryStore store)
        {
            _store = store;
            _coins = store.Users.ToDictionary(u => u, u => u.Coins);
            _quantities = store.UserQuotes.ToDictionary(uq => uq, uq => uq.Quantity);
            _userQuoteCount = store.UserQuotes.Count;
            _openingCount = store.Openings.Count;
        }

        public Task CommitAsync(CancellationToken ct = default) { _committed = true; return Task.CompletedTask; }

        public ValueTask DisposeAsync()
        {
            if (!_committed)
            {
                foreach (var (u, c) in _coins) u.Coins = c;
                foreach (var (uq, q) in _quantities) uq.Quantity = q;
                _store.UserQuotes.RemoveRange(_userQuoteCount, _store.UserQuotes.Count - _userQuoteCount);
                _store.Openings.RemoveRange(_openingCount, _store.Openings.Count - _openingCount);
                _store._pendingUserQuotes.Clear();
                _store._pendingOpenings.Clear();
            }
            return ValueTask.CompletedTask;
        }
    }
}
