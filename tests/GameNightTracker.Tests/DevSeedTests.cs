using GameNightTracker.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Tests;

public class DevSeedTests
{
    [Fact]
    public async Task Seeding_twice_adds_the_data_only_once()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();

        await DevSeed.SeedAsync(testDb.Db);
        var players = await testDb.Db.Players.CountAsync();
        var attendances = await testDb.Db.Attendances.CountAsync();
        await DevSeed.SeedAsync(testDb.Db);

        Assert.NotEqual(0, players);
        Assert.Equal(players, await testDb.Db.Players.CountAsync());
        Assert.Equal(attendances, await testDb.Db.Attendances.CountAsync());
    }

    // The seed writes straight to the database, so it skips the checks the API would make.
    [Fact]
    public async Task Seeded_data_follows_the_api_rules()
    {
        await using var testDb = await SqliteTestDb.CreateAsync();

        await DevSeed.SeedAsync(testDb.Db);
        testDb.Db.ChangeTracker.Clear();

        var players = await testDb.Db.Players.ToListAsync();
        Assert.All(players, p => Assert.Equal(p.Email.Trim().ToLowerInvariant(), p.Email));

        var nights = await testDb.Db.GameNights.Include(n => n.Game).Include(n => n.Attendances).ToListAsync();
        Assert.NotEmpty(nights);
        Assert.All(nights, n => Assert.True(n.Attendances.Count <= n.Game.MaxPlayers));
    }
}
