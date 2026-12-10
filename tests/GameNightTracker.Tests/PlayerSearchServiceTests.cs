using System.ComponentModel.DataAnnotations;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using GameNightTracker.Api.Services;

namespace GameNightTracker.Tests;

public class PlayerSearchServiceTests
{
    private static readonly DateOnly October = new(2026, 10, 10);
    private static readonly DateOnly November = new(2026, 11, 14);

    [Fact]
    public async Task No_filters_returns_every_player_with_all_their_nights()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery());

        Assert.Equal(["Ada Lovelace", "Adam Smith", "Grace Hopper"], players.Select(p => p.Name));
        Assert.Equal([October, November], players[0].Nights.Select(n => n.Date));
        var night = players[0].Nights[1];
        Assert.Equal("Azul", night.GameTitle);
        Assert.Equal(5, night.Score);
        Assert.Equal(testDb.Db.GameNights.Single(n => n.Date == November).Id, night.GameNightId);
        Assert.Equal("ada@example.com", players[0].Email);
    }

    [Fact]
    public async Task SortBy_email_orders_the_players_by_email()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { SortBy = "email" });

        // ada@, grace@, smith@: not the same order as by name.
        Assert.Equal(["Ada Lovelace", "Grace Hopper", "Adam Smith"], players.Select(p => p.Name));
    }

    [Fact]
    public async Task Name_search_ignores_case_and_outer_spaces()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { Name = "  ADA " });

        Assert.Equal(["Ada Lovelace", "Adam Smith"], players.Select(p => p.Name));
    }

    [Fact]
    public async Task Name_only_search_keeps_a_player_with_no_nights()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { Name = "grace" });

        Assert.Empty(Assert.Single(players).Nights);
    }

    [Fact]
    public async Task Email_search_matches_part_of_the_address()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { Email = "EXAMPLE.ORG" });

        Assert.Equal("Adam Smith", Assert.Single(players).Name);
    }

    [Fact]
    public async Task Game_filter_narrows_both_the_players_and_their_nights()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { GameTitle = "AZUL" });

        var ada = Assert.Single(players);
        Assert.Equal("Ada Lovelace", ada.Name);
        Assert.Equal("Azul", Assert.Single(ada.Nights).GameTitle);
    }

    [Fact]
    public async Task Date_range_includes_both_end_dates()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { From = November, To = November });

        var ada = Assert.Single(players);
        Assert.Equal(November, Assert.Single(ada.Nights).Date);
    }

    [Fact]
    public async Task From_alone_drops_earlier_nights_and_players()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { From = November });

        var ada = Assert.Single(players);
        Assert.Equal(November, Assert.Single(ada.Nights).Date);
    }

    [Fact]
    public async Task To_alone_drops_later_nights()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { To = October });

        Assert.Equal(["Ada Lovelace", "Adam Smith"], players.Select(p => p.Name));
        Assert.All(players, p => Assert.Equal(October, Assert.Single(p.Nights).Date));
    }

    [Fact]
    public async Task Filters_are_combined_with_and()
    {
        await using var testDb = await CreateDb();

        var players = await Search(testDb, new PlayerSearchQuery { Name = "adam", GameTitle = "azul" });

        Assert.Empty(players);
    }

    [Fact]
    public void Validation_fails_only_when_from_is_after_to()
    {
        Assert.False(IsValid(new PlayerSearchQuery { From = November, To = October }));
        Assert.True(IsValid(new PlayerSearchQuery { From = November, To = November }));
        Assert.True(IsValid(new PlayerSearchQuery { From = November }));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("name", true)]
    [InlineData("EMAIL", true)]
    [InlineData("age", false)]
    [InlineData("Id", false)] // a real property, but not on the list
    public void Validation_allows_only_listed_sort_fields(string? sortBy, bool expected)
    {
        Assert.Equal(expected, IsValid(new PlayerSearchQuery { SortBy = sortBy }));
    }

    private static bool IsValid(PlayerSearchQuery query) =>
        Validator.TryValidateObject(query, new ValidationContext(query), null, validateAllProperties: true);

    private static Task<List<PlayerSearchResultDto>> Search(SqliteTestDb testDb, PlayerSearchQuery query) =>
        new PlayerSearchService(testDb.Db).SearchAsync(query);

    // Ada played both games, Adam only Catan, Grace never played.
    private static async Task<SqliteTestDb> CreateDb()
    {
        var testDb = await SqliteTestDb.CreateAsync();
        var ada = new Player { Name = "Ada Lovelace", Email = "ada@example.com" };
        var adam = new Player { Name = "Adam Smith", Email = "smith@example.org" };
        var grace = new Player { Name = "Grace Hopper", Email = "grace@example.com" };
        testDb.Db.Players.AddRange(grace, adam, ada);
        // The later night is added first, so date ordering is really tested.
        testDb.Db.GameNights.AddRange(
            new GameNight
            {
                Date = November,
                Location = "Library",
                Game = new Game { Title = "Azul", MinPlayers = 2, MaxPlayers = 4 },
                Attendances = [new Attendance { Player = ada, Score = 5 }]
            },
            new GameNight
            {
                Date = October,
                Location = "Kitchen table",
                Game = new Game { Title = "Catan", MinPlayers = 3, MaxPlayers = 4 },
                Attendances = [new Attendance { Player = ada, Score = 10 }, new Attendance { Player = adam }]
            });
        await testDb.Db.SaveChangesAsync();
        testDb.Db.ChangeTracker.Clear();
        return testDb;
    }
}
