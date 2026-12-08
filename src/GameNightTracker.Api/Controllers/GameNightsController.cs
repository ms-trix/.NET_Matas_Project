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
            .OrderBy(n => n.Date)
            .ThenBy(n => n.Id)
            .ToListAsync();

        return nights.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GameNightResponseDto>> GetById(int id)
    {
        var night = await db.GameNights.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id);
        if (night is null)
        {
            return NotFound();
        }

        return ToDto(night);
    }

    [HttpPost]
    public async Task<ActionResult<GameNightResponseDto>> Create(GameNightWriteDto dto)
    {
        if (!await db.Games.AnyAsync(g => g.Id == dto.GameId))
        {
            return UnknownGame();
        }

        var night = new GameNight
        {
            Date = dto.Date!.Value, // [Required] guarantees a value
            Location = dto.Location,
            GameId = dto.GameId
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

        if (!await db.Games.AnyAsync(g => g.Id == dto.GameId))
        {
            return UnknownGame();
        }

        night.Date = dto.Date!.Value;
        night.Location = dto.Location;
        night.GameId = dto.GameId;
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
        GameId = night.GameId
    };
}
