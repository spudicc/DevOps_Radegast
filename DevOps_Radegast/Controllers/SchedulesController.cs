using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Data;
using DevOps_Radegast.Models;
using DevOps_Radegast.DTOs;

namespace DevOps_Radegast.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SchedulesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public SchedulesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ScheduleResponseDto>>> GetSchedules([FromQuery] int? courseId = null)
    {
        var query = _context.Schedules
            .Include(s => s.Course)
            .AsQueryable();

        if (courseId.HasValue)
            query = query.Where(s => s.CourseId == courseId);

        var schedules = await query
            .Select(s => new ScheduleResponseDto(
                s.Id,
                s.CourseId,
                s.Course.Code,
                s.Course.Name,
                s.DayOfWeek,
                s.StartTime,
                s.EndTime,
                s.Room,
                s.EffectiveFrom,
                s.EffectiveUntil
            ))
            .ToListAsync();

        return Ok(schedules);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ScheduleResponseDto>> GetSchedule(int id)
    {
        var schedule = await _context.Schedules
            .Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (schedule == null)
            return NotFound();

        return Ok(new ScheduleResponseDto(
            schedule.Id,
            schedule.CourseId,
            schedule.Course.Code,
            schedule.Course.Name,
            schedule.DayOfWeek,
            schedule.StartTime,
            schedule.EndTime,
            schedule.Room,
            schedule.EffectiveFrom,
            schedule.EffectiveUntil
        ));
    }

    [HttpPost]
    public async Task<ActionResult<ScheduleResponseDto>> CreateSchedule(CreateScheduleDto dto)
    {
        var course = await _context.Courses.FindAsync(dto.CourseId);
        if (course == null)
            return BadRequest("Course not found");

        if (dto.StartTime >= dto.EndTime)
            return BadRequest("Start time must be before end time");

        var hasConflict = await _context.Schedules
            .AnyAsync(s =>
                s.CourseId == dto.CourseId &&
                s.DayOfWeek == dto.DayOfWeek &&
                s.EffectiveUntil == null &&
                ((dto.StartTime >= s.StartTime && dto.StartTime < s.EndTime) ||
                 (dto.EndTime > s.StartTime && dto.EndTime <= s.EndTime)));

        if (hasConflict)
            return BadRequest("Schedule conflicts with existing schedule for this course");

        var schedule = new Schedule
        {
            CourseId = dto.CourseId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Room = dto.Room,
            EffectiveFrom = dto.EffectiveFrom,
            EffectiveUntil = dto.EffectiveUntil
        };

        _context.Schedules.Add(schedule);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetSchedule), new { id = schedule.Id },
            new ScheduleResponseDto(
                schedule.Id,
                schedule.CourseId,
                course.Code,
                course.Name,
                schedule.DayOfWeek,
                schedule.StartTime,
                schedule.EndTime,
                schedule.Room,
                schedule.EffectiveFrom,
                schedule.EffectiveUntil
            ));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSchedule(int id, UpdateScheduleDto dto)
    {
        var schedule = await _context.Schedules.FindAsync(id);
        if (schedule == null)
            return NotFound();

        var startTime = dto.StartTime ?? schedule.StartTime;
        var endTime = dto.EndTime ?? schedule.EndTime;

        if (startTime >= endTime)
            return BadRequest("Start time must be before end time");

        if (dto.DayOfWeek.HasValue) schedule.DayOfWeek = dto.DayOfWeek.Value;
        if (dto.StartTime.HasValue) schedule.StartTime = dto.StartTime.Value;
        if (dto.EndTime.HasValue) schedule.EndTime = dto.EndTime.Value;
        if (dto.Room != null) schedule.Room = dto.Room;
        if (dto.EffectiveFrom.HasValue) schedule.EffectiveFrom = dto.EffectiveFrom.Value;
        if (dto.EffectiveUntil.HasValue) schedule.EffectiveUntil = dto.EffectiveUntil;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSchedule(int id)
    {
        var schedule = await _context.Schedules.FindAsync(id);
        if (schedule == null)
            return NotFound();

        _context.Schedules.Remove(schedule);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
