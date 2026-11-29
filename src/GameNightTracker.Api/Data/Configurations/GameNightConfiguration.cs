using GameNightTracker.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameNightTracker.Api.Data.Configurations;

public class GameNightConfiguration : IEntityTypeConfiguration<GameNight>
{
    public void Configure(EntityTypeBuilder<GameNight> builder)
    {
        builder.ToTable("GameNights");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Date)
            .IsRequired();

        builder.Property(n => n.Location)
            .IsRequired()
            .HasMaxLength(200);

        builder.HasMany(n => n.Attendances)
            .WithOne(a => a.GameNight)
            .HasForeignKey(a => a.GameNightId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
