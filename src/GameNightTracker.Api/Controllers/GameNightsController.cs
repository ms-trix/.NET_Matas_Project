using GameNightTracker.Api.Data;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Api.Controllers;

[ApiController]
[Route("api/game-nights")]
public class GameNightsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GameNightResponseDto>>> GetAll()
    {
        var nights = await db.GameNights
            .AsNoTracking()
            .Include(n => n.Game)
            .OrderBy(n => n.Date)
            .ThenBy(n => n.Id)
            .ToListAsync();

        return nights.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GameNightResponseDto>> GetById(int id)
    {
        var night = await db.GameNights
            .AsNoTracking()
            .Include(n => n.Game)
            .FirstOrDefaultAsync(n => n.Id == id);
        if (night is null)
        {
            return NotFound();
        }

        return ToDto(night);
    }

    [HttpGet("{id:int}/players")]
    public async Task<ActionResult<List<RosterEntryDto>>> GetPlayers(int id)
    {
        // An empty list is a valid answer, so check separately that the night exists.
        if (!await db.GameNights.AnyAsync(n => n.Id == id))
        {
            return NotFound();
        }

        return await db.Attendances
            .Where(a => a.GameNightId == id)
            .OrderBy(a => a.Player.Name)
            .ThenBy(a => a.PlayerId)
            .Select(a => new RosterEntryDto
            {
                AttendanceId = a.Id,
                PlayerId = a.PlayerId,
                Name = a.Player.Name,
                Score = a.Score
            })
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<GameNightResponseDto>> Create(GameNightWriteDto dto)
    {
        var game = await db.Games.FindAsync(dto.GameId);
        if (game is null)
        {
            return UnknownGame();
        }

        var night = new GameNight
        {
            Date = dto.Date!.Value, // [Required] guarantees a value
            Location = dto.Location,
            Game = game
        };

        db.GameNights.Add(night);
        await db.SaveChangesAsync();

        return Created($"/api/game-nights/{night.Id}", ToDto(night));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GameNightResponseDto>> Update(int id, GameNightWriteDto dto)
    {
        var night = await db.GameNights.FirstOrDefaultAsync(n => n.Id == id);
        if (night is null)
        {
            return NotFound();
        }

        var game = await db.Games.FindAsync(dto.GameId);
        if (game is null)
        {
            return UnknownGame();
        }

        // The players already on this night must fit the chosen game.
        if (await db.Attendances.CountAsync(a => a.GameNightId == id) > game.MaxPlayers)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Too many players for this game",
                Detail = "This night has more players than the game allows."
            });
        }

        night.Date = dto.Date!.Value;
        night.Location = dto.Location;
        night.Game = game;
        await db.SaveChangesAsync();

        return ToDto(night);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var night = await db.GameNights.FirstOrDefaultAsync(n => n.Id == id);
        if (night is null)
        {
            return NotFound();
        }

        // The database also deletes this night's attendances (cascade).
        db.GameNights.Remove(night);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private BadRequestObjectResult UnknownGame() => BadRequest(new ProblemDetails
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Game does not exist",
        Detail = "GameId must be the id of an existing game."
    });

    private static GameNightResponseDto ToDto(GameNight night) => new()
    {
        Id = night.Id,
        Date = night.Date,
        Location = night.Location,
        GameId = night.GameId,
        GameTitle = night.Game.Title
    };
}
