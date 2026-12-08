using GameNightTracker.Api.Data;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Api.Controllers;

[ApiController]
[Route("api/players")]
public class PlayersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PlayerResponseDto>>> GetAll()
    {
        var players = await db.Players
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .ToListAsync();

        return players.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PlayerResponseDto>> GetById(int id)
    {
        var player = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (player is null)
        {
            return NotFound();
        }

        return ToDto(player);
    }

    [HttpPost]
    public async Task<ActionResult<PlayerResponseDto>> Create(PlayerWriteDto dto)
    {
        // Check before saving so the client gets a clean 409 instead of a database error.
        if (await db.Players.AnyAsync(p => p.Email == dto.Email))
        {
            return EmailTaken();
        }

        var player = new Player { Name = dto.Name, Email = dto.Email };

        db.Players.Add(player);
        await db.SaveChangesAsync();

        return Created($"/api/players/{player.Id}", ToDto(player));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PlayerResponseDto>> Update(int id, PlayerWriteDto dto)
    {
        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == id);
        if (player is null)
        {
            return NotFound();
        }

        // Skip this player, so keeping the same email is not a conflict.
        if (await db.Players.AnyAsync(p => p.Email == dto.Email && p.Id != id))
        {
            return EmailTaken();
        }

        player.Name = dto.Name;
        player.Email = dto.Email;
        await db.SaveChangesAsync();

        return ToDto(player);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == id);
        if (player is null)
        {
            return NotFound();
        }

        // The database also deletes this player's attendances (cascade).
        db.Players.Remove(player);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private ConflictObjectResult EmailTaken() => Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Email already in use",
        Detail = "Another player already has this email."
    });

    private static PlayerResponseDto ToDto(Player player) => new()
    {
        Id = player.Id,
        Name = player.Name,
        Email = player.Email
    };
}
