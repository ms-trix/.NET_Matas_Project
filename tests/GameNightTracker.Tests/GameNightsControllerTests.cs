using System.ComponentModel.DataAnnotations;
using GameNightTracker.Api.Controllers;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace GameNightTracker.Tests;

public class GameNightsControllerTests
{
    [Fact]
    public async Task Create_returns_201_with_location()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = await AddGame(testDb, "Catan");
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Create(NightDto(game.Id, "  Kitchen table  "));

        var created = Assert.IsType<CreatedResult>(result.Result);
        var dto = Assert.IsType<GameNightResponseDto>(created.Value);
        Assert.Equal($"/api/game-nights/{dto.Id}", created.Location);
        Assert.Equal("Catan", dto.GameTitle);
        testDb.Db.ChangeTracker.Clear();
        var saved = testDb.Db.GameNights.Single();
        Assert.Equal("Kitchen table", saved.Location);
        Assert.Equal(new DateOnly(2026, 11, 29), saved.Date);
        Assert.Equal(game.Id, saved.GameId);
    }

    [Fact]
    public async Task Create_returns_400_when_game_does_not_exist()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Create(NightDto(gameId: 999));

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(0, testDb.Db.GameNights.Count());
    }

    [Fact]
    public async Task GetAll_returns_nights_ordered_by_date()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = await AddGame(testDb, "Catan");
        testDb.Db.GameNights.AddRange(
            new GameNight { Date = new DateOnly(2026, 12, 5), Location = "Library", GameId = game.Id },
            new GameNight { Date = new DateOnly(2026, 11, 29), Location = "Kitchen table", GameId = game.Id });
        await testDb.Db.SaveChangesAsync();
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.GetAll();

        var nights = Assert.IsType<List<GameNightResponseDto>>(result.Value);
        Assert.Equal(["Kitchen table", "Library"], nights.Select(n => n.Location));
        Assert.All(nights, n => Assert.Equal("Catan", n.GameTitle));
    }

    [Fact]
    public async Task GetById_returns_night()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.GetById(night.Id);

        Assert.Equal("Kitchen table", result.Value!.Location);
        Assert.Equal(night.GameId, result.Value.GameId);
        Assert.Equal("Catan", result.Value.GameTitle);
    }

    [Fact]
    public async Task GetById_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.GetById(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Update_changes_night()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        var otherGame = await AddGame(testDb, "Azul");
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Update(night.Id, NightDto(otherGame.Id, "Library"));

        Assert.Equal("Library", result.Value!.Location);
        Assert.Equal("Azul", result.Value.GameTitle);
        testDb.Db.ChangeTracker.Clear();
        var saved = testDb.Db.GameNights.Single();
        Assert.Equal("Library", saved.Location);
        Assert.Equal(otherGame.Id, saved.GameId);
    }

    [Fact]
    public async Task Update_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = await AddGame(testDb, "Catan");
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Update(999, NightDto(game.Id));

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Update_returns_400_when_game_does_not_exist()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Update(night.Id, NightDto(gameId: 999));

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task Delete_removes_night_and_its_attendances()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        testDb.Db.Attendances.Add(new Attendance
        {
            GameNightId = night.Id,
            Player = new Player { Name = "Ada", Email = "ada@example.com" }
        });
        await testDb.Db.SaveChangesAsync();
        // Forget the seeded objects, so the database itself has to do the cascade.
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Delete(night.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(0, testDb.Db.GameNights.Count());
        Assert.Equal(0, testDb.Db.Attendances.Count());
        Assert.Equal(1, testDb.Db.Players.Count());
    }

    [Fact]
    public async Task Delete_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Delete(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetPlayers_returns_this_nights_players_ordered_by_name_with_scores()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        var otherNight = new GameNight { Date = new DateOnly(2026, 12, 5), Location = "Library", GameId = night.GameId };
        var grace = new Player { Name = "Grace", Email = "grace@example.com" };
        var ada = new Player { Name = "Ada", Email = "ada@example.com" };
        var alan = new Player { Name = "Alan", Email = "alan@example.com" };
        testDb.Db.Attendances.AddRange(
            new Attendance { GameNightId = night.Id, Player = grace, Score = 7 },
            new Attendance { GameNightId = night.Id, Player = ada },
            new Attendance { GameNight = otherNight, Player = alan });
        await testDb.Db.SaveChangesAsync();
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.GetPlayers(night.Id);

        var players = Assert.IsType<List<RosterEntryDto>>(result.Value);
        Assert.Equal(["Ada", "Grace"], players.Select(p => p.Name));
        Assert.Equal([null, 7], players.Select(p => p.Score));
        Assert.Equal(ada.Id, players[0].PlayerId);
        var adaAttendance = testDb.Db.Attendances.Single(a => a.PlayerId == ada.Id);
        Assert.Equal(adaAttendance.Id, players[0].AttendanceId);
    }

    // An existing night with no players is an empty list, not a 404.
    [Fact]
    public async Task GetPlayers_returns_empty_list_when_nobody_attends()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.GetPlayers(night.Id);

        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task GetPlayers_returns_404_when_night_is_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.GetPlayers(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Update_returns_409_when_players_do_not_fit_the_new_game()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        await AddAttendances(testDb, night.Id, count: 3);
        var duel = await AddGame(testDb, "Duel", maxPlayers: 2);
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Update(night.Id, NightDto(duel.Id));

        Assert.IsType<ConflictObjectResult>(result.Result);
        testDb.Db.ChangeTracker.Clear();
        Assert.Equal(night.GameId, testDb.Db.GameNights.Single().GameId);
    }

    [Fact]
    public async Task Update_allows_a_new_game_that_is_exactly_full()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb);
        await AddAttendances(testDb, night.Id, count: 2);
        var duel = await AddGame(testDb, "Duel", maxPlayers: 2);
        testDb.Db.ChangeTracker.Clear();
        var controller = new GameNightsController(testDb.Db);

        var result = await controller.Update(night.Id, NightDto(duel.Id));

        Assert.Equal(duel.Id, result.Value!.GameId);
    }

    [Fact]
    public void Validation_fails_when_fields_are_missing()
    {
        var dto = new GameNightWriteDto();
        var errors = new List<ValidationResult>();

        Validator.TryValidateObject(dto, new ValidationContext(dto), errors, validateAllProperties: true);

        var members = errors.SelectMany(e => e.MemberNames).ToList();
        Assert.Contains(nameof(GameNightWriteDto.Date), members);
        Assert.Contains(nameof(GameNightWriteDto.Location), members);
        Assert.Contains(nameof(GameNightWriteDto.GameId), members);
    }

    private static async Task<GameNight> AddNight(SqliteTestDb testDb)
    {
        var game = await AddGame(testDb, "Catan");
        var night = new GameNight { Date = new DateOnly(2026, 11, 29), Location = "Kitchen table", GameId = game.Id };
        testDb.Db.GameNights.Add(night);
        await testDb.Db.SaveChangesAsync();
        return night;
    }

    private static async Task AddAttendances(SqliteTestDb testDb, int nightId, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            var player = new Player { Name = $"Player {i}", Email = $"player{i}@example.com" };
            testDb.Db.Attendances.Add(new Attendance { GameNightId = nightId, Player = player });
        }

        await testDb.Db.SaveChangesAsync();
    }

    private static async Task<Game> AddGame(SqliteTestDb testDb, string title, int maxPlayers = 4)
    {
        var game = new Game { Title = title, MinPlayers = 2, MaxPlayers = maxPlayers };
        testDb.Db.Games.Add(game);
        await testDb.Db.SaveChangesAsync();
        return game;
    }

    private static GameNightWriteDto NightDto(int gameId, string location = "Kitchen table") =>
        new() { Date = new DateOnly(2026, 11, 29), Location = location, GameId = gameId };
}
