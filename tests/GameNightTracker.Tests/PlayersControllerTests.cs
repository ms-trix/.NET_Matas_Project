using System.ComponentModel.DataAnnotations;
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
    public async Task Create_returns_201_and_saves_cleaned_name_and_email()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Create(new PlayerWriteDto { Name = "  Ada  ", Email = " Ada@Example.COM " });

        var created = Assert.IsType<CreatedResult>(result.Result);
        var dto = Assert.IsType<PlayerResponseDto>(created.Value);
        Assert.Equal($"/api/players/{dto.Id}", created.Location);
        testDb.Db.ChangeTracker.Clear();
        var saved = testDb.Db.Players.Single();
        Assert.Equal("Ada", saved.Name);
        Assert.Equal("ada@example.com", saved.Email);
    }

    [Fact]
    public async Task Create_returns_409_when_email_exists_in_another_case()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        testDb.Db.Players.Add(new Player { Name = "Ada", Email = "ada@example.com" });
        await testDb.Db.SaveChangesAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Create(new PlayerWriteDto { Name = "Other Ada", Email = "ADA@example.com" });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(1, testDb.Db.Players.Count());
    }

    [Fact]
    public async Task Update_changes_player()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var player = new Player { Name = "Ada", Email = "ada@example.com" };
        testDb.Db.Players.Add(player);
        await testDb.Db.SaveChangesAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Update(player.Id, new PlayerWriteDto { Name = "Ada L", Email = "lovelace@example.com" });

        Assert.Equal("Ada L", result.Value!.Name);
        testDb.Db.ChangeTracker.Clear();
        var saved = testDb.Db.Players.Single();
        Assert.Equal("Ada L", saved.Name);
        Assert.Equal("lovelace@example.com", saved.Email);
    }

    // A player must not conflict with their own email.
    [Fact]
    public async Task Update_allows_keeping_own_email()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var player = new Player { Name = "Ada", Email = "ada@example.com" };
        testDb.Db.Players.Add(player);
        await testDb.Db.SaveChangesAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Update(player.Id, new PlayerWriteDto { Name = "Ada L", Email = "ADA@example.com" });

        Assert.Equal("ada@example.com", result.Value!.Email);
    }

    [Fact]
    public async Task Update_returns_409_when_email_belongs_to_another_player()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var grace = new Player { Name = "Grace", Email = "grace@example.com" };
        testDb.Db.Players.AddRange(new Player { Name = "Ada", Email = "ada@example.com" }, grace);
        await testDb.Db.SaveChangesAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Update(grace.Id, new PlayerWriteDto { Name = "Grace", Email = "Ada@example.com" });

        Assert.IsType<ConflictObjectResult>(result.Result);
        testDb.Db.ChangeTracker.Clear();
        Assert.Equal("grace@example.com", testDb.Db.Players.Single(p => p.Id == grace.Id).Email);
    }

    [Fact]
    public async Task Update_returns_404_when_missing()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();
        var controller = new PlayersController(testDb.Db);

        var result = await controller.Update(999, new PlayerWriteDto { Name = "Ada", Email = "ada@example.com" });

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

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validation_fails_when_name_and_email_are_blank(string? value)
    {
        var dto = new PlayerWriteDto { Name = value!, Email = value! };

        var members = Validate(dto).SelectMany(e => e.MemberNames).ToList();

        Assert.Contains(nameof(PlayerWriteDto.Name), members);
        Assert.Contains(nameof(PlayerWriteDto.Email), members);
    }

    [Fact]
    public void Validation_fails_when_email_is_not_an_address()
    {
        var dto = new PlayerWriteDto { Name = "Ada", Email = "not-an-email" };

        var errors = Validate(dto);

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(PlayerWriteDto.Email)));
    }

    [Fact]
    public void Validation_checks_length_after_trimming()
    {
        var fits = new PlayerWriteDto { Name = "  " + new string('a', 200) + "  ", Email = "ada@example.com" };
        var tooLong = new PlayerWriteDto { Name = new string('a', 201), Email = "ada@example.com" };

        Assert.Empty(Validate(fits));
        Assert.NotEmpty(Validate(tooLong));
    }

    // Controllers called directly skip model validation, so we run the validators ourselves.
    private static List<ValidationResult> Validate(PlayerWriteDto dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }
}
