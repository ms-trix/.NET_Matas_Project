using GameNightTracker.Api.Data;
using GameNightTracker.Api.Dtos;
using GameNightTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameNightTracker.Api.Controllers;

// Attendances are read through the game night's player list, so there are no GET endpoints here.
[ApiController]
[Route("api/attendances")]
public class AttendancesController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<AttendanceResponseDto>> Create(AttendanceCreateDto dto)
    {
        var night = await db.GameNights
            .Include(n => n.Game)
            .FirstOrDefaultAsync(n => n.Id == dto.GameNightId);
        if (night is null)
        {
            return BadRequest(Error(StatusCodes.Status400BadRequest, "Game night does not exist"));
        }

        if (!await db.Players.AnyAsync(p => p.Id == dto.PlayerId))
        {
            return BadRequest(Error(StatusCodes.Status400BadRequest, "Player does not exist"));
        }

        if (await db.Attendances.AnyAsync(a => a.PlayerId == dto.PlayerId && a.GameNightId == dto.GameNightId))
        {
            return Conflict(Error(StatusCodes.Status409Conflict, "Player has already joined this night"));
        }

        // ">=" because one more player is about to be added.
        if (await db.Attendances.CountAsync(a => a.GameNightId == dto.GameNightId) >= night.Game.MaxPlayers)
        {
            return Conflict(Error(StatusCodes.Status409Conflict, "Game night is full"));
        }

        var attendance = new Attendance
        {
            PlayerId = dto.PlayerId,
            GameNightId = dto.GameNightId,
            Score = dto.Score
        };

        db.Attendances.Add(attendance);
        await db.SaveChangesAsync();

        return Created($"/api/game-nights/{attendance.GameNightId}/players", ToDto(attendance));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AttendanceResponseDto>> Update(int id, AttendanceScoreDto dto)
    {
        var attendance = await db.Attendances.FirstOrDefaultAsync(a => a.Id == id);
        if (attendance is null)
        {
            return NotFound();
        }

        attendance.Score = dto.Score;
        await db.SaveChangesAsync();

        return ToDto(attendance);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var attendance = await db.Attendances.FirstOrDefaultAsync(a => a.Id == id);
        if (attendance is null)
        {
            return NotFound();
        }

        db.Attendances.Remove(attendance);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static ProblemDetails Error(int status, string title) => new() { Status = status, Title = title };

    private static AttendanceResponseDto ToDto(Attendance attendance) => new()
    {
        Id = attendance.Id,
        PlayerId = attendance.PlayerId,
        GameNightId = attendance.GameNightId,
        Score = attendance.Score
    };
}
