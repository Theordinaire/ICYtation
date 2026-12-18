using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>Nom de la propriété fantôme mappée sur la colonne système PostgreSQL xmin.</summary>
    public const string RowVersion = "RowVersion";

    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users", t => t.HasCheckConstraint("ck_users_coins", "coins >= 0"));
        b.Property(u => u.Username).HasMaxLength(32).IsRequired();
        b.HasIndex(u => u.Username).IsUnique();
        b.Property(u => u.PasswordHash).HasMaxLength(100).IsRequired();

        // Concurrence optimiste via xmin : deux opérations simultanées sur le même
        // solde ne peuvent pas s'écraser (la seconde échoue avec un conflit).
        b.Property<uint>(RowVersion).IsRowVersion();
    }
}

public class UserQuoteConfiguration : IEntityTypeConfiguration<UserQuote>
{
    public void Configure(EntityTypeBuilder<UserQuote> b)
    {
        b.ToTable("user_quotes", t => t.HasCheckConstraint("ck_user_quotes_quantity", "quantity >= 1"));
        b.HasKey(uq => new { uq.UserId, uq.QuoteId });
        b.HasOne(uq => uq.User)
            .WithMany(u => u.Collection)
            .HasForeignKey(uq => uq.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne(uq => uq.Quote)
            .WithMany()
            .HasForeignKey(uq => uq.QuoteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BoosterOpeningConfiguration : IEntityTypeConfiguration<BoosterOpening>
{
    public void Configure(EntityTypeBuilder<BoosterOpening> b)
    {
        b.ToTable("booster_openings");
        b.HasOne(o => o.User)
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne(o => o.BoosterType)
            .WithMany()
            .HasForeignKey(o => o.BoosterTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasMany(o => o.Cards)
            .WithOne(c => c.BoosterOpening)
            .HasForeignKey(c => c.BoosterOpeningId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(o => new { o.UserId, o.OpenedAt });
    }
}

public class BoosterOpeningCardConfiguration : IEntityTypeConfiguration<BoosterOpeningCard>
{
    public void Configure(EntityTypeBuilder<BoosterOpeningCard> b)
    {
        b.ToTable("booster_opening_cards");
        b.HasOne(c => c.Quote)
            .WithMany()
            .HasForeignKey(c => c.QuoteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
