using System.Linq.Expressions;
using GameNightTracker.Api.Data;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Api.Services;

// Builds the query step by step: a filter is added only when the caller filled it in.
public class PlayerSearchService(AppDbContext db) : IPlayerSearchService
{
    public async Task<List<PlayerSearchResultDto>> SearchAsync(PlayerSearchQuery query)
    {
        // The night filters. Nothing runs yet, this only describes which attendances count.
        IQueryable<Attendance> attendances = db.Attendances;
        var hasNightFilter = false;

        if (!string.IsNullOrWhiteSpace(query.GameTitle))
        {
            var title = Normalize(query.GameTitle);
            attendances = attendances.Where(a => a.GameNight.Game.Title.ToLower().Contains(title));
            hasNightFilter = true;
        }

        if (query.From is not null)
        {
            attendances = attendances.Where(a => a.GameNight.Date >= query.From);
            hasNightFilter = true;
        }

        if (query.To is not null)
        {
            attendances = attendances.Where(a => a.GameNight.Date <= query.To);
            hasNightFilter = true;
        }

        // Start from Players, so a player with no nights can still be found by name or email.
        IQueryable<Player> players = db.Players;

        if (!string.IsNullOrWhiteSpace(query.Name))
        {
            var name = Normalize(query.Name);
            players = players.Where(p => p.Name.ToLower().Contains(name));
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            var email = Normalize(query.Email);
            players = players.Where(p => p.Email.ToLower().Contains(email));
        }

        // First use of the night filters: keep only players with a matching night.
        if (hasNightFilter)
        {
            players = players.Where(p => attendances.Any(a => a.PlayerId == p.Id));
        }

        // Build "p => p.Name" or "p => p.Email" by hand, from the sortBy value.
        var sortBy = string.IsNullOrWhiteSpace(query.SortBy) ? "name" : query.SortBy;
        var parameter = Expression.Parameter(typeof(Player), "p");
        var property = Expression.Property(parameter, PlayerSearchQuery.SortFields[sortBy]);
        var sortKey = Expression.Lambda<Func<Player, string>>(property, parameter);

        return await players
            .OrderBy(sortKey)
            .ThenBy(p => p.Id)
            .Select(p => new PlayerSearchResultDto
            {
                Id = p.Id,
                Name = p.Name,
                Email = p.Email,
                // Second use: show only the matching nights.
                Nights = attendances
                    .Where(a => a.PlayerId == p.Id)
                    .OrderBy(a => a.GameNight.Date)
                    .ThenBy(a => a.GameNightId)
                    .Select(a => new PlayerNightDto
                    {
                        GameNightId = a.GameNightId,
                        Date = a.GameNight.Date,
                        GameTitle = a.GameNight.Game.Title,
                        Score = a.Score
                    })
                    .ToList()
            })
            .ToListAsync();
    }

    private static string Normalize(string text) => text.Trim().ToLowerInvariant();
}
