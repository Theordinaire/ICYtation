using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuoteBoosters.Core.Entities;

namespace QuoteBoosters.Infrastructure.Persistence.Configurations;

public class RarityConfiguration : IEntityTypeConfiguration<Rarity>
{
    public void Configure(EntityTypeBuilder<Rarity> b)
    {
        b.ToTable("rarities", t =>
        {
            t.HasCheckConstraint("ck_rarities_drop_weight", "drop_weight >= 0");
            t.HasCheckConstraint("ck_rarities_sell_value", "sell_value >= 0");
        });
        b.Property(r => r.Name).HasMaxLength(50).IsRequired();
        b.HasIndex(r => r.Name).IsUnique();
        b.Property(r => r.ColorHex).HasMaxLength(9).IsRequired().HasDefaultValue("#FFFFFF");
        b.Property(r => r.SortOrder).HasDefaultValue(0);
        b.Property(r => r.SellValue).HasDefaultValue(0);
    }
}

public class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> b)
    {
        b.ToTable("quotes");
        b.Property(q => q.Text).HasMaxLength(1000).IsRequired();
        b.Property(q => q.Author).HasMaxLength(200).IsRequired();
        // Défaut SQL "true" pour faciliter les INSERT dans pgAdmin ; le sentinel évite
        // qu'EF omette la valeur false lors d'un insert depuis le code.
        b.Property(q => q.IsActive).HasDefaultValue(true).HasSentinel(true);
        b.HasOne(q => q.Rarity)
            .WithMany(r => r.Quotes)
            .HasForeignKey(q => q.RarityId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(q => new { q.RarityId, q.IsActive });
    }
}

public class BoosterTypeConfiguration : IEntityTypeConfiguration<BoosterType>
{
    public void Configure(EntityTypeBuilder<BoosterType> b)
    {
        b.ToTable("booster_types", t =>
        {
            t.HasCheckConstraint("ck_booster_types_price", "price >= 0");
            t.HasCheckConstraint("ck_booster_types_card_count", "card_count > 0");
        });
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true).HasSentinel(true);
    }
}
