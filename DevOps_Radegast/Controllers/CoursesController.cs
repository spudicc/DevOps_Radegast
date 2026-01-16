using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Data;
using DevOps_Radegast.Models;
using DevOps_Radegast.DTOs;

namespace DevOps_Radegast.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CoursesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseResponseDto>>> GetCourses([FromQuery] bool includeArchived = false)
    {
        var query = _context.Courses
            .Include(c => c.Teacher).ThenInclude(t => t!.User)
            .Include(c => c.Enrollments)
            .AsQueryable();

        if (!includeArchived)
            query = query.Where(c => c.Status != CourseStatus.Archived);

        var courses = await query
            .Select(c => new CourseResponseDto(
                c.Id,
                c.Code,
                c.Name,
                c.Description,
                c.Credits,
                c.TeacherId,
                c.Teacher != null ? c.Teacher.User.FullName : null,
                c.MaxEnrollment,
                c.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved),
                c.Status,
                c.CreatedAt
            ))
            .ToListAsync();

        return Ok(courses);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CourseDetailDto>> GetCourse(int id)
    {
        var course = await _context.Courses
            .Include(c => c.Teacher).ThenInclude(t => t!.User)
            .Include(c => c.Enrollments)
            .Include(c => c.Schedules)
            .Include(c => c.Prerequisites).ThenInclude(p => p.PrerequisiteCourse)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null)
            return NotFound();

        TeacherResponseDto? teacherDto = null;
        if (course.Teacher != null)
        {
            teacherDto = new TeacherResponseDto(
                course.Teacher.Id,
                course.Teacher.UserId,
                course.Teacher.User.Email,
                course.Teacher.User.FirstName,
                course.Teacher.User.LastName,
                course.Teacher.User.FullName,
                course.Teacher.EmployeeNumber,
                course.Teacher.Department,
                course.Teacher.HireDate,
                course.Teacher.Specialization,
                course.Teacher.User.IsActive
            );
        }

        var schedules = course.Schedules.Select(s => new ScheduleResponseDto(
            s.Id,
            s.CourseId,
            course.Code,
            course.Name,
            s.DayOfWeek,
            s.StartTime,
            s.EndTime,
            s.Room,
            s.EffectiveFrom,
            s.EffectiveUntil
        )).ToList();

        var prerequisites = course.Prerequisites.Select(p => new CoursePrerequisiteDto(
            p.Id,
            p.PrerequisiteCourseId,
            p.PrerequisiteCourse.Code,
            p.PrerequisiteCourse.Name,
            p.MinimumGrade
        )).ToList();

        return Ok(new CourseDetailDto(
            course.Id,
            course.Code,
            course.Name,
            course.Description,
            course.Credits,
            teacherDto,
            course.MaxEnrollment,
            course.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved),
            course.Status,
            course.CreatedAt,
            schedules,
            prerequisites
        ));
    }

    [HttpPost]
    public async Task<ActionResult<CourseResponseDto>> CreateCourse(CreateCourseDto dto)
    {
        if (await _context.Courses.AnyAsync(c => c.Code == dto.Code))
            return BadRequest("Course code already exists");

        if (dto.TeacherId.HasValue)
        {
            var teacher = await _context.Teachers.FindAsync(dto.TeacherId);
            if (teacher == null)
                return BadRequest("Teacher not found");
        }

        var course = new Course
        {
            Code = dto.Code,
            Name = dto.Name,
            Description = dto.Description,
            Credits = dto.Credits,
            TeacherId = dto.TeacherId,
            MaxEnrollment = dto.MaxEnrollment
        };

        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        string? teacherName = null;
        if (dto.TeacherId.HasValue)
        {
            var teacher = await _context.Teachers
                .Include(t => t.User)
                .FirstAsync(t => t.Id == dto.TeacherId);
            teacherName = teacher.User.FullName;
        }

        return CreatedAtAction(nameof(GetCourse), new { id = course.Id },
            new CourseResponseDto(
                course.Id,
                course.Code,
                course.Name,
                course.Description,
                course.Credits,
                course.TeacherId,
                teacherName,
                course.MaxEnrollment,
                0,
                course.Status,
                course.CreatedAt
            ));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCourse(int id, UpdateCourseDto dto)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
            return NotFound();

        if (dto.Code != null && dto.Code != course.Code)
        {
            if (await _context.Courses.AnyAsync(c => c.Code == dto.Code))
                return BadRequest("Course code already exists");
            course.Code = dto.Code;
        }

        if (dto.TeacherId.HasValue)
        {
            var teacher = await _context.Teachers.FindAsync(dto.TeacherId);
            if (teacher == null)
                return BadRequest("Teacher not found");
        }

        if (dto.Name != null) course.Name = dto.Name;
        if (dto.Description != null) course.Description = dto.Description;
        if (dto.Credits.HasValue) course.Credits = dto.Credits.Value;
        if (dto.TeacherId.HasValue) course.TeacherId = dto.TeacherId;
        if (dto.MaxEnrollment.HasValue) course.MaxEnrollment = dto.MaxEnrollment.Value;
        if (dto.Status.HasValue) course.Status = dto.Status.Value;

        course.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
            return NotFound();

        course.Status = CourseStatus.Archived;
        course.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id}/archive")]
    public async Task<IActionResult> ArchiveCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
            return NotFound();

        course.Status = CourseStatus.Archived;
        course.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id}/activate")]
    public async Task<IActionResult> ActivateCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
            return NotFound();

        course.Status = CourseStatus.Active;
        course.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id}/prerequisites")]
    public async Task<IActionResult> AddPrerequisite(int id, AddPrerequisiteDto dto)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
            return NotFound();

        var prerequisiteCourse = await _context.Courses.FindAsync(dto.PrerequisiteCourseId);
        if (prerequisiteCourse == null)
            return BadRequest("Prerequisite course not found");

        if (id == dto.PrerequisiteCourseId)
            return BadRequest("A course cannot be its own prerequisite");

        if (await _context.CoursePrerequisites.AnyAsync(cp =>
            cp.CourseId == id && cp.PrerequisiteCourseId == dto.PrerequisiteCourseId))
            return BadRequest("Prerequisite already exists");

        var prerequisite = new CoursePrerequisite
        {
            CourseId = id,
            PrerequisiteCourseId = dto.PrerequisiteCourseId,
            MinimumGrade = dto.MinimumGrade
        };

        _context.CoursePrerequisites.Add(prerequisite);
        await _context.SaveChangesAsync();

        return Ok();
    }

    [HttpDelete("{id}/prerequisites/{prerequisiteId}")]
    public async Task<IActionResult> RemovePrerequisite(int id, int prerequisiteId)
    {
        var prerequisite = await _context.CoursePrerequisites
            .FirstOrDefaultAsync(cp => cp.CourseId == id && cp.PrerequisiteCourseId == prerequisiteId);

        if (prerequisite == null)
            return NotFound();

        _context.CoursePrerequisites.Remove(prerequisite);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}/students")]
    public async Task<ActionResult<IEnumerable<StudentResponseDto>>> GetCourseStudents(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
            return NotFound();

        var students = await _context.Enrollments
            .Include(e => e.Student).ThenInclude(s => s.User)
            .Where(e => e.CourseId == id && e.Status == EnrollmentStatus.Approved)
            .Select(e => new StudentResponseDto(
                e.Student.Id,
                e.Student.UserId,
                e.Student.User.Email,
                e.Student.User.FirstName,
                e.Student.User.LastName,
                e.Student.User.FullName,
                e.Student.StudentNumber,
                e.Student.EnrollmentDate,
                e.Student.Program,
                e.Student.YearLevel,
                e.Student.User.IsActive
            ))
            .ToListAsync();

        return Ok(students);
    }
}
