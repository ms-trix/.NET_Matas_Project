using System.ComponentModel.DataAnnotations;
using GameNightTracker.Api.Controllers;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace GameNightTracker.Tests;

public class AttendancesControllerTests
{
    [Fact]
    public async Task Create_returns_201_pointing_to_the_nights_player_list()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb, maxPlayers: 4);
        await AddPlayer(testDb, "ada"); // so the joining player's id differs from the night's id
        var grace = await AddPlayer(testDb, "grace");
        testDb.Db.ChangeTracker.Clear();
        var controller = new AttendancesController(testDb.Db);

        var result = await controller.Create(Join(grace.Id, night.Id, score: 7));

        var created = Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal($"/api/game-nights/{night.Id}/players", created.Location);
        testDb.Db.ChangeTracker.Clear();
        var saved = testDb.Db.Attendances.Single();
        Assert.Equal(grace.Id, saved.PlayerId);
        Assert.Equal(night.Id, saved.GameNightId);
        Assert.Equal(7, saved.Score);
        var dto = Assert.IsType<AttendanceResponseDto>(created.Value);
        Assert.Equal(saved.Id, dto.Id);
    }

    [Theory]
    [InlineData(999, null)]
    [InlineData(null, 999)]
    public async Task Create_returns_400_when_player_or_night_does_not_exist(int? playerId, int? nightId)
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb, maxPlayers: 4);
        var ada = await AddPlayer(testDb, "ada");
        var controller = new AttendancesController(testDb.Db);

        var result = await controller.Create(Join(playerId ?? ada.Id, nightId ?? night.Id));

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(0, testDb.Db.Attendances.Count());
    }

    [Fact]
    public async Task Create_returns_409_when_player_already_joined()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb, maxPlayers: 4);
        var ada = await AddPlayer(testDb, "ada");
        var controller = new AttendancesController(testDb.Db);
        await controller.Create(Join(ada.Id, night.Id));

        var result = await controller.Create(Join(ada.Id, night.Id));

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(1, testDb.Db.Attendances.Count());
    }

    [Fact]
    public async Task Create_allows_the_last_seat_and_returns_409_after_it()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var night = await AddNight(testDb, maxPlayers: 2);
        var ada = await AddPlayer(testDb, "ada");
        var grace = await AddPlayer(testDb, "grace");
        var alan = await AddPlayer(testDb, "alan");
        var controller = new AttendancesController(testDb.Db);
        await controller.Create(Join(ada.Id, night.Id));

        var lastSeat = await controller.Create(Join(grace.Id, night.Id));
        var oneTooMany = await controller.Create(Join(alan.Id, night.Id));

        Assert.IsType<CreatedResult>(lastSeat.Result);
        Assert.IsType<ConflictObjectResult>(oneTooMany.Result);
        Assert.Equal(2, testDb.Db.Attendances.Count());
    }

    [Fact]
    public async Task Create_does_not_count_players_from_other_nights()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var fullNight = await AddNight(testDb, maxPlayers: 1);
        var otherNight = new GameNight { Date = new DateOnly(2026, 12, 5), Location = "Library", GameId = fullNight.GameId };
        testDb.Db.GameNights.Add(otherNight);
        await testDb.Db.SaveChangesAsync();
        var ada = await AddPlayer(testDb, "ada");
        var grace = await AddPlayer(testDb, "grace");
        var controller = new AttendancesController(testDb.Db);
        await controller.Create(Join(ada.Id, fullNight.Id));

        var result = await controller.Create(Join(grace.Id, otherNight.Id));

        Assert.IsType<CreatedResult>(result.Result);
    }

    [Fact]
    public void Validation_fails_when_ids_are_missing()
    {
        var dto = new AttendanceCreateDto();
        var errors = new List<ValidationResult>();

        Validator.TryValidateObject(dto, new ValidationContext(dto), errors, validateAllProperties: true);

        var members = errors.SelectMany(e => e.MemberNames).ToList();
        Assert.Contains(nameof(AttendanceCreateDto.PlayerId), members);
        Assert.Contains(nameof(AttendanceCreateDto.GameNightId), members);
    }

    private static async Task<GameNight> AddNight(SqliteTestDb testDb, int maxPlayers)
    {
        var night = new GameNight
        {
            Date = new DateOnly(2026, 11, 29),
            Location = "Kitchen table",
            Game = new Game { Title = "Catan", MinPlayers = 1, MaxPlayers = maxPlayers }
        };
        testDb.Db.GameNights.Add(night);
        await testDb.Db.SaveChangesAsync();
        return night;
    }

    private static async Task<Player> AddPlayer(SqliteTestDb testDb, string name)
    {
        var player = new Player { Name = name, Email = $"{name}@example.com" };
        testDb.Db.Players.Add(player);
        await testDb.Db.SaveChangesAsync();
        return player;
    }

    private static AttendanceCreateDto Join(int playerId, int nightId, int? score = null) =>
        new() { PlayerId = playerId, GameNightId = nightId, Score = score };
}
