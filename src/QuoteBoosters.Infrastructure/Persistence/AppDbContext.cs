using Microsoft.EntityFrameworkCore;
using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Rarity> Rarities => Set<Rarity>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<BoosterType> BoosterTypes => Set<BoosterType>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserQuote> UserQuotes => Set<UserQuote>();
    public DbSet<BoosterOpening> BoosterOpenings => Set<BoosterOpening>();
    public DbSet<BoosterOpeningCard> BoosterOpeningCards => Set<BoosterOpeningCard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
