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

    private static PlayerResponseDto ToDto(Player player) => new()
    {
        Id = player.Id,
        Name = player.Name,
        Email = player.Email
    };
}
