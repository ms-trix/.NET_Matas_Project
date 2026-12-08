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
        Assert.Equal(grace.Id, dto.PlayerId);
        Assert.Equal(night.Id, dto.GameNightId);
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
    public async Task Create_checks_duplicates_and_seats_per_night()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var fullNight = await AddNight(testDb, maxPlayers: 1);
        var otherNight = new GameNight { Date = new DateOnly(2026, 12, 5), Location = "Library", GameId = fullNight.GameId };
        testDb.Db.GameNights.Add(otherNight);
        await testDb.Db.SaveChangesAsync();
        var ada = await AddPlayer(testDb, "ada");
        var controller = new AttendancesController(testDb.Db);
        await controller.Create(Join(ada.Id, fullNight.Id));

        // Same player, and the first night is full: the other night must still accept her.
        var result = await controller.Create(Join(ada.Id, otherNight.Id));

        Assert.IsType<CreatedResult>(result.Result);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(null)] // an empty score clears it
    public async Task Update_sets_only_the_score(int? score)
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var attendance = await AddAttendance(testDb, score: 7);
        var controller = new AttendancesController(testDb.Db);

        var result = await controller.Update(attendance.Id, new AttendanceScoreDto { Score = score });

        Assert.Equal(score, result.Value!.Score);
        testDb.Db.ChangeTracker.Clear();
        var saved = testDb.Db.Attendances.Single(a => a.Id == attendance.Id);
        Assert.Equal(score, saved.Score);
        Assert.Equal(attendance.PlayerId, saved.PlayerId);
        Assert.Equal(attendance.GameNightId, saved.GameNightId);
    }

    [Fact]
    public async Task Update_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new AttendancesController(testDb.Db);

        var result = await controller.Update(999, new AttendanceScoreDto { Score = 1 });

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Delete_removes_only_the_attendance()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var attendance = await AddAttendance(testDb, score: 7);
        var controller = new AttendancesController(testDb.Db);

        var result = await controller.Delete(attendance.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.NotEqual(attendance.Id, testDb.Db.Attendances.Single().Id);
        Assert.Equal(2, testDb.Db.Players.Count());
        Assert.Equal(1, testDb.Db.GameNights.Count());
    }

    [Fact]
    public async Task Delete_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new AttendancesController(testDb.Db);

        var result = await controller.Delete(999);

        Assert.IsType<NotFoundResult>(result);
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

    private static async Task<Attendance> AddAttendance(SqliteTestDb testDb, int? score)
    {
        var night = await AddNight(testDb, maxPlayers: 4);
        var other = await AddPlayer(testDb, "grace");
        var player = await AddPlayer(testDb, "ada");
        // A second row first, so the tests fail if the wrong attendance is picked.
        testDb.Db.Attendances.Add(new Attendance { PlayerId = other.Id, GameNightId = night.Id, Score = 3 });
        await testDb.Db.SaveChangesAsync();
        var attendance = new Attendance { PlayerId = player.Id, GameNightId = night.Id, Score = score };
        testDb.Db.Attendances.Add(attendance);
        await testDb.Db.SaveChangesAsync();
        testDb.Db.ChangeTracker.Clear();
        return attendance;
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
