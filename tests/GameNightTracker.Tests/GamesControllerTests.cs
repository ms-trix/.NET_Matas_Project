using System.ComponentModel.DataAnnotations;
using GameNightTracker.Api.Controllers;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace GameNightTracker.Tests;

public class GamesControllerTests
{
    [Fact]
    public async Task GetAll_returns_games_ordered_by_title()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        testDb.Db.Games.AddRange(
            new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 },
            new Game { Title = "Azul", MinPlayers = 2, MaxPlayers = 4 });
        await testDb.Db.SaveChangesAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.GetAll();

        var games = Assert.IsType<List<GameResponseDto>>(result.Value);
        Assert.Equal(["Azul", "Catan"], games.Select(g => g.Title));
    }

    [Fact]
    public async Task GetById_returns_game()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        testDb.Db.Games.Add(game);
        await testDb.Db.SaveChangesAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.GetById(game.Id);

        Assert.Equal("Catan", result.Value!.Title);
        Assert.Equal(3, result.Value.MinPlayers);
        Assert.Equal(4, result.Value.MaxPlayers);
    }

    [Fact]
    public async Task GetById_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.GetById(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Create_returns_201_with_location()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.Create(new GameWriteDto { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 });

        var created = Assert.IsType<CreatedResult>(result.Result);
        var dto = Assert.IsType<GameResponseDto>(created.Value);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal($"/api/games/{dto.Id}", created.Location);
        Assert.Equal(1, testDb.Db.Games.Count());
    }

    [Fact]
    public async Task Create_trims_title_before_saving()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GamesController(testDb.Db);

        await controller.Create(new GameWriteDto { Title = "  Catan  ", MinPlayers = 3, MaxPlayers = 4 });

        testDb.Db.ChangeTracker.Clear();
        Assert.Equal("Catan", testDb.Db.Games.Single().Title);
    }

    [Fact]
    public void Validation_fails_when_title_is_only_spaces()
    {
        var dto = new GameWriteDto { Title = "   ", MinPlayers = 3, MaxPlayers = 4 };

        var errors = Validate(dto);

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(GameWriteDto.Title)));
    }

    [Fact]
    public void Validation_fails_when_min_is_greater_than_max()
    {
        var dto = new GameWriteDto { Title = "Catan", MinPlayers = 5, MaxPlayers = 4 };

        var errors = Validate(dto);

        Assert.Contains(errors, e => e.ErrorMessage!.Contains("MinPlayers"));
    }

    [Fact]
    public void Validation_fails_when_players_are_not_positive_or_title_is_empty()
    {
        var dto = new GameWriteDto { Title = "", MinPlayers = 0, MaxPlayers = -1 };

        var errors = Validate(dto);

        var members = errors.SelectMany(e => e.MemberNames).ToList();
        Assert.Contains(nameof(GameWriteDto.Title), members);
        Assert.Contains(nameof(GameWriteDto.MinPlayers), members);
        Assert.Contains(nameof(GameWriteDto.MaxPlayers), members);
    }

    [Fact]
    public void Validation_passes_for_valid_game()
    {
        var dto = new GameWriteDto { Title = "Catan", MinPlayers = 3, MaxPlayers = 3 };

        Assert.Empty(Validate(dto));
    }

    [Fact]
    public async Task Update_changes_game()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        testDb.Db.Games.Add(game);
        await testDb.Db.SaveChangesAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.Update(game.Id, new GameWriteDto { Title = "Catan 2", MinPlayers = 2, MaxPlayers = 6 });

        Assert.Equal("Catan 2", result.Value!.Title);
        testDb.Db.ChangeTracker.Clear();
        var saved = await testDb.Db.Games.FindAsync(game.Id);
        Assert.Equal("Catan 2", saved!.Title);
        Assert.Equal(2, saved.MinPlayers);
        Assert.Equal(6, saved.MaxPlayers);
    }

    [Fact]
    public async Task Update_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.Update(999, new GameWriteDto { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 });

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Update_returns_409_when_max_players_drops_below_a_nights_attendance()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = await AddGameWithThreePlayerNight(testDb);
        var controller = new GamesController(testDb.Db);

        var result = await controller.Update(game.Id, new GameWriteDto { Title = "Catan", MinPlayers = 2, MaxPlayers = 2 });

        Assert.IsType<ConflictObjectResult>(result.Result);
        testDb.Db.ChangeTracker.Clear();
        Assert.Equal(4, testDb.Db.Games.Single().MaxPlayers);
    }

    [Fact]
    public async Task Update_allows_max_players_equal_to_attendance()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = await AddGameWithThreePlayerNight(testDb);
        var controller = new GamesController(testDb.Db);

        var result = await controller.Update(game.Id, new GameWriteDto { Title = "Catan", MinPlayers = 2, MaxPlayers = 3 });

        Assert.Equal(3, result.Value!.MaxPlayers);
    }

    [Fact]
    public async Task Delete_removes_game()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        testDb.Db.Games.Add(game);
        await testDb.Db.SaveChangesAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.Delete(game.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(0, testDb.Db.Games.Count());
    }

    [Fact]
    public async Task Delete_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.Delete(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_returns_409_when_game_night_exists()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        testDb.Db.Games.Add(game);
        await testDb.Db.SaveChangesAsync();
        testDb.Db.GameNights.Add(new GameNight
        {
            Date = new DateOnly(2026, 11, 29),
            Location = "Kitchen table",
            GameId = game.Id
        });
        await testDb.Db.SaveChangesAsync();
        var controller = new GamesController(testDb.Db);

        var result = await controller.Delete(game.Id);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(1, testDb.Db.Games.Count());
    }

    private static async Task<Game> AddGameWithThreePlayerNight(SqliteTestDb testDb)
    {
        var game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 };
        var night = new GameNight { Date = new DateOnly(2026, 11, 29), Location = "Kitchen table", Game = game };
        for (var i = 1; i <= 3; i++)
        {
            var player = new Player { Name = $"Player {i}", Email = $"player{i}@example.com" };
            testDb.Db.Attendances.Add(new Attendance { GameNight = night, Player = player });
        }

        await testDb.Db.SaveChangesAsync();
        testDb.Db.ChangeTracker.Clear();
        return game;
    }

    // Controllers called directly skip model validation, so we run the validators ourselves.
    private static List<ValidationResult> Validate(GameWriteDto dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }
}
