using GameNightTracker.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameNightTracker.Api.Data.Configurations;

public class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Games");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(g => g.MinPlayers)
            .IsRequired();

        builder.Property(g => g.MaxPlayers)
            .IsRequired();

        builder.HasMany(g => g.GameNights)
            .WithOne(n => n.Game)
            .HasForeignKey(n => n.GameId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
