using GameNightTracker.Api.Data;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Api.Controllers;

[ApiController]
[Route("api/games")]
public class GamesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GameResponseDto>>> GetAll()
    {
        var games = await db.Games
            .AsNoTracking()
            .OrderBy(g => g.Title)
            .ToListAsync();

        return games.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GameResponseDto>> GetById(int id)
    {
        var game = await db.Games.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);
        if (game is null)
        {
            return NotFound();
        }

        return ToDto(game);
    }

    [HttpPost]
    public async Task<ActionResult<GameResponseDto>> Create(GameWriteDto dto)
    {
        var game = new Game
        {
            Title = dto.Title.Trim(),
            MinPlayers = dto.MinPlayers,
            MaxPlayers = dto.MaxPlayers
        };

        db.Games.Add(game);
        await db.SaveChangesAsync();

        return Created($"/api/games/{game.Id}", ToDto(game));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GameResponseDto>> Update(int id, GameWriteDto dto)
    {
        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == id);
        if (game is null)
        {
            return NotFound();
        }

        // No night of this game may end up with more players than the new maximum.
        if (await db.GameNights.AnyAsync(n => n.GameId == id && n.Attendances.Count > dto.MaxPlayers))
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Game nights have more players",
                Detail = "A night of this game has more players than the new MaxPlayers."
            });
        }

        game.Title = dto.Title.Trim();
        game.MinPlayers = dto.MinPlayers;
        game.MaxPlayers = dto.MaxPlayers;
        await db.SaveChangesAsync();

        return ToDto(game);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == id);
        if (game is null)
        {
            return NotFound();
        }

        // Check before saving so the client gets a clean 409 instead of a database error.
        if (await db.GameNights.AnyAsync(n => n.GameId == id))
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Game has game nights",
                Detail = "Delete or change the game nights that use this game first."
            });
        }

        db.Games.Remove(game);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static GameResponseDto ToDto(Game game) => new()
    {
        Id = game.Id,
        Title = game.Title,
        MinPlayers = game.MinPlayers,
        MaxPlayers = game.MaxPlayers
    };
}
