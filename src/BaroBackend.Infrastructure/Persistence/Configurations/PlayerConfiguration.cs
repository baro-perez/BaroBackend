using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BaroBackend.Domain.Metagame;

namespace BaroBackend.Infrastructure.Persistence.Configurations;

public sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public const string PlayerIdKey = "PlayerId";
    public static class TableNames
    {
        public const string Players = "players";
        public const string PlayerHeroes = "player_heroes";
        public const string PlayerResources = "player_resources";
    }
    public static class FieldNames
    {
        public static class ResourceBalance
        {
            public const string ResourceId = "resource_id";
        }
    }

    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name)
            .HasColumnType(PostgresConstants.CaseInsensitiveText)
            .IsRequired();
        builder.HasIndex(p => p.Name).IsUnique();

        builder.Property<long>(Player.DbRevisionFieldName)
            .IsConcurrencyToken();

        builder.OwnsMany(p => p.Balances, resourceBalanceBuilder =>
        {
            resourceBalanceBuilder.WithOwner().HasForeignKey(PlayerIdKey);
            resourceBalanceBuilder.HasKey(PlayerIdKey, nameof(ResourceBalance.ResourceId));
            resourceBalanceBuilder.Property(b => b.ResourceId).HasMaxLength(64);
            resourceBalanceBuilder.ToTable(TableNames.PlayerResources, t =>
            {
                t.HasCheckConstraint("ck_resource_balances_amount_non_negative",
                    "amount >= 0");
            });
        });
        builder.Navigation(p => p.Balances).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(p => p.Heroes, heroBuilder =>
        {
            heroBuilder.WithOwner().HasForeignKey(PlayerIdKey);
            heroBuilder.HasKey(PlayerIdKey, nameof(PlayerHero.HeroId));
            heroBuilder.Property(b => b.HeroId).HasMaxLength(64);
            heroBuilder.ToTable(TableNames.PlayerHeroes, t =>
            {
                t.HasCheckConstraint("ck_player_hero_level_is_positive",
                    "level >= 1");
            });
        });
        builder.Navigation(p => p.Heroes).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(TableNames.Players, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("ck_players_name_length", "char_length(name) between 3 and 32");
        });
    }
}
