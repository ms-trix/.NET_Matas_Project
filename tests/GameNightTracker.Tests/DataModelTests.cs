using GameNightTracker.Api.Data;
using GameNightTracker.Api.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Tests;

public class DataModelTests
{
    [Fact]
    public async Task Duplicate_attendance_for_same_player_and_night_is_rejected()
    {
        await using var db = await CreateDbAsync();

        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        var player = new Player { Name = "Ada Lovelace", Email = "ada@example.com" };
        db.Games.Add(game);
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var night = new GameNight
        {
            Date = new DateOnly(2026, 11, 29),
            Location = "Kitchen table",
            GameId = game.Id
        };
        db.GameNights.Add(night);
        await db.SaveChangesAsync();

        db.Attendances.Add(new Attendance
        {
            PlayerId = player.Id,
            GameNightId = night.Id,
            Score = 10
        });
        await db.SaveChangesAsync();

        Assert.Equal(1, await db.Attendances.CountAsync());

        db.Attendances.Add(new Attendance
        {
            PlayerId = player.Id,
            GameNightId = night.Id,
            Score = 11
        });
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Duplicate_email_is_rejected()
    {
        await using var db = await CreateDbAsync();

        db.Players.Add(new Player { Name = "Ada", Email = "ada@example.com" });
        await db.SaveChangesAsync();

        db.Players.Add(new Player { Name = "Other Ada", Email = "ada@example.com" });
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Deleting_game_with_nights_is_restricted()
    {
        await using var db = await CreateDbAsync();

        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        db.Games.Add(game);
        await db.SaveChangesAsync();

        db.GameNights.Add(new GameNight
        {
            Date = new DateOnly(2026, 11, 29),
            Location = "Kitchen table",
            GameId = game.Id
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var gameToDelete = await db.Games.SingleAsync(g => g.Id == game.Id);
        db.Games.Remove(gameToDelete);
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Deleting_game_night_cascades_attendances()
    {
        await using var db = await CreateDbAsync();

        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        var player = new Player { Name = "Ada Lovelace", Email = "ada@example.com" };
        db.Games.Add(game);
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var night = new GameNight
        {
            Date = new DateOnly(2026, 11, 29),
            Location = "Kitchen table",
            GameId = game.Id
        };
        db.GameNights.Add(night);
        await db.SaveChangesAsync();

        db.Attendances.Add(new Attendance
        {
            PlayerId = player.Id,
            GameNightId = night.Id,
            Score = 10
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var nightToDelete = await db.GameNights.SingleAsync(n => n.Id == night.Id);
        db.GameNights.Remove(nightToDelete);
        await db.SaveChangesAsync();

        Assert.Equal(0, await db.Attendances.CountAsync());
        Assert.Equal(1, await db.Players.CountAsync());
        Assert.Equal(1, await db.Games.CountAsync());
    }

    private static async Task<AppDbContext> CreateDbAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }
}
