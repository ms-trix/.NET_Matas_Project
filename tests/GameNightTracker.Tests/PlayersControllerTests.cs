using GameNightTracker.Api.Controllers;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace GameNightTracker.Tests;

public class PlayersControllerTests
{
    [Fact]
    public async Task GetAll_returns_players_ordered_by_name()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        testDb.Db.Players.AddRange(
            new Player { Name = "Grace", Email = "grace@example.com" },
            new Player { Name = "Ada", Email = "ada@example.com" });
        await testDb.Db.SaveChangesAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.GetAll();

        var players = Assert.IsType<List<PlayerResponseDto>>(result.Value);
        Assert.Equal(["Ada", "Grace"], players.Select(p => p.Name));
    }

    [Fact]
    public async Task GetById_returns_player()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var player = new Player { Name = "Ada", Email = "ada@example.com" };
        testDb.Db.Players.Add(player);
        await testDb.Db.SaveChangesAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.GetById(player.Id);

        Assert.Equal("Ada", result.Value!.Name);
        Assert.Equal("ada@example.com", result.Value.Email);
    }

    [Fact]
    public async Task GetById_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.GetById(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Delete_removes_player_and_their_attendances()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var player = new Player { Name = "Ada", Email = "ada@example.com" };
        var night = new GameNight
        {
            Date = new DateOnly(2026, 11, 29),
            Location = "Kitchen table",
            Game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 }
        };
        testDb.Db.Attendances.Add(new Attendance { Player = player, GameNight = night });
        await testDb.Db.SaveChangesAsync();
        // Forget the seeded objects, so the database itself has to do the cascade.
        testDb.Db.ChangeTracker.Clear();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Delete(player.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(0, testDb.Db.Players.Count());
        Assert.Equal(0, testDb.Db.Attendances.Count());
        Assert.Equal(1, testDb.Db.GameNights.Count());
    }

    [Fact]
    public async Task Delete_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Delete(999);

        Assert.IsType<NotFoundResult>(result);
    }
}
