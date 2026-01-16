using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Data;
using DevOps_Radegast.Models;
using DevOps_Radegast.DTOs;

namespace DevOps_Radegast.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TeachersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TeachersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TeacherResponseDto>>> GetTeachers()
    {
        var teachers = await _context.Teachers
            .Include(t => t.User)
            .Where(t => t.User.IsActive)
            .Select(t => new TeacherResponseDto(
                t.Id,
                t.UserId,
                t.User.Email,
                t.User.FirstName,
                t.User.LastName,
                t.User.FullName,
                t.EmployeeNumber,
                t.Department,
                t.HireDate,
                t.Specialization,
                t.User.IsActive
            ))
            .ToListAsync();

        return Ok(teachers);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TeacherResponseDto>> GetTeacher(int id)
    {
        var teacher = await _context.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (teacher == null)
            return NotFound();

        return Ok(new TeacherResponseDto(
            teacher.Id,
            teacher.UserId,
            teacher.User.Email,
            teacher.User.FirstName,
            teacher.User.LastName,
            teacher.User.FullName,
            teacher.EmployeeNumber,
            teacher.Department,
            teacher.HireDate,
            teacher.Specialization,
            teacher.User.IsActive
        ));
    }

    [HttpPost]
    public async Task<ActionResult<TeacherResponseDto>> CreateTeacher(CreateTeacherDto dto)
    {
        if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            return BadRequest("Email already exists");

        if (await _context.Teachers.AnyAsync(t => t.EmployeeNumber == dto.EmployeeNumber))
            return BadRequest("Employee number already exists");

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCryptHashPassword(dto.Password),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Role = UserRole.Teacher
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var teacher = new Teacher
        {
            UserId = user.Id,
            EmployeeNumber = dto.EmployeeNumber,
            Department = dto.Department,
            HireDate = DateTime.UtcNow,
            Specialization = dto.Specialization
        };

        _context.Teachers.Add(teacher);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTeacher), new { id = teacher.Id },
            new TeacherResponseDto(
                teacher.Id,
                teacher.UserId,
                user.Email,
                user.FirstName,
                user.LastName,
                user.FullName,
                teacher.EmployeeNumber,
                teacher.Department,
                teacher.HireDate,
                teacher.Specialization,
                user.IsActive
            ));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTeacher(int id, UpdateTeacherDto dto)
    {
        var teacher = await _context.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (teacher == null)
            return NotFound();

        if (dto.Email != null && dto.Email != teacher.User.Email)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Email already exists");
            teacher.User.Email = dto.Email;
        }

        if (dto.FirstName != null) teacher.User.FirstName = dto.FirstName;
        if (dto.LastName != null) teacher.User.LastName = dto.LastName;
        if (dto.Department != null) teacher.Department = dto.Department;
        if (dto.Specialization != null) teacher.Specialization = dto.Specialization;
        if (dto.IsActive != null) teacher.User.IsActive = dto.IsActive.Value;

        teacher.User.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTeacher(int id)
    {
        var teacher = await _context.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (teacher == null)
            return NotFound();

        teacher.User.IsActive = false;
        teacher.User.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}/courses")]
    public async Task<ActionResult<IEnumerable<CourseResponseDto>>> GetTeacherCourses(int id)
    {
        var teacher = await _context.Teachers.FindAsync(id);
        if (teacher == null)
            return NotFound();

        var courses = await _context.Courses
            .Include(c => c.Teacher).ThenInclude(t => t!.User)
            .Include(c => c.Enrollments)
            .Where(c => c.TeacherId == id)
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

    private static string BCryptHashPassword(string password)
    {
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(password + "_hashed"));
    }
}
