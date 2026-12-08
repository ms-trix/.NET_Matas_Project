using GameNightTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Api.Data;

// Demo data for local development.
public static class DevSeed
{
    public static async Task SeedAsync(AppDbContext db)
    {
        // Only fill an empty database, so restarting the app adds nothing twice.
        if (await db.Players.AnyAsync() || await db.Games.AnyAsync())
        {
            return;
        }

        // Emails must be lowercase here, because the seed skips the API's cleanup.
        var lovelace = new Player { Name = "Ada Lovelace", Email = "countess@example.com" };
        var byron = new Player { Name = "Ada Byron", Email = "poet@example.com" };
        var alan = new Player { Name = "Alan Turing", Email = "enigma@example.com" };
        var grace = new Player { Name = "Grace Hopper", Email = "admiral@example.com" }; // no nights
        db.Players.AddRange(lovelace, byron, alan, grace);

        var catan = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        var chess = new Game { Title = "Chess", MinPlayers = 2, MaxPlayers = 2 };
        db.Games.AddRange(catan, chess);

        db.GameNights.AddRange(
            new GameNight
            {
                Date = new DateOnly(2026, 10, 10),
                Location = "Kitchen table",
                Game = catan,
                Attendances =
                [
                    new Attendance { Player = lovelace, Score = 10 },
                    new Attendance { Player = byron, Score = 8 },
                    new Attendance { Player = alan, Score = 7 }
                ]
            },
            new GameNight
            {
                Date = new DateOnly(2026, 11, 14),
                Location = "Library",
                Game = chess,
                Attendances = // already full: Chess allows 2
                [
                    new Attendance { Player = lovelace, Score = 1 },
                    new Attendance { Player = alan, Score = 0 }
                ]
            },
            new GameNight
            {
                Date = new DateOnly(2026, 11, 28),
                Location = "Student lounge",
                Game = catan,
                Attendances =
                [
                    new Attendance { Player = lovelace, Score = 9 },
                    new Attendance { Player = byron }, // no score recorded
                    new Attendance { Player = alan, Score = 11 }
                ]
            });

        await db.SaveChangesAsync();
    }
}
