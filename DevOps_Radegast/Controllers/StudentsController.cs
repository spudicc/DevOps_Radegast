using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Data;
using DevOps_Radegast.Models;
using DevOps_Radegast.DTOs;

namespace DevOps_Radegast.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public StudentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<StudentResponseDto>>> GetStudents()
    {
        var students = await _context.Students
            .Include(s => s.User)
            .Where(s => s.User.IsActive)
            .Select(s => new StudentResponseDto(
                s.Id,
                s.UserId,
                s.User.Email,
                s.User.FirstName,
                s.User.LastName,
                s.User.FullName,
                s.StudentNumber,
                s.EnrollmentDate,
                s.Program,
                s.YearLevel,
                s.User.IsActive
            ))
            .ToListAsync();

        return Ok(students);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<StudentResponseDto>> GetStudent(int id)
    {
        var student = await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student == null)
            return NotFound();

        return Ok(new StudentResponseDto(
            student.Id,
            student.UserId,
            student.User.Email,
            student.User.FirstName,
            student.User.LastName,
            student.User.FullName,
            student.StudentNumber,
            student.EnrollmentDate,
            student.Program,
            student.YearLevel,
            student.User.IsActive
        ));
    }

    [HttpPost]
    public async Task<ActionResult<StudentResponseDto>> CreateStudent(CreateStudentDto dto)
    {
        if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            return BadRequest("Email already exists");

        if (await _context.Students.AnyAsync(s => s.StudentNumber == dto.StudentNumber))
            return BadRequest("Student number already exists");

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCryptHashPassword(dto.Password),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Role = UserRole.Student
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var student = new Student
        {
            UserId = user.Id,
            StudentNumber = dto.StudentNumber,
            EnrollmentDate = DateTime.UtcNow,
            Program = dto.Program,
            YearLevel = dto.YearLevel
        };

        _context.Students.Add(student);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetStudent), new { id = student.Id },
            new StudentResponseDto(
                student.Id,
                student.UserId,
                user.Email,
                user.FirstName,
                user.LastName,
                user.FullName,
                student.StudentNumber,
                student.EnrollmentDate,
                student.Program,
                student.YearLevel,
                user.IsActive
            ));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateStudent(int id, UpdateStudentDto dto)
    {
        var student = await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student == null)
            return NotFound();

        if (dto.Email != null && dto.Email != student.User.Email)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Email already exists");
            student.User.Email = dto.Email;
        }

        if (dto.FirstName != null) student.User.FirstName = dto.FirstName;
        if (dto.LastName != null) student.User.LastName = dto.LastName;
        if (dto.Program != null) student.Program = dto.Program;
        if (dto.YearLevel != null) student.YearLevel = dto.YearLevel;
        if (dto.IsActive != null) student.User.IsActive = dto.IsActive.Value;

        student.User.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var student = await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student == null)
            return NotFound();

        student.User.IsActive = false;
        student.User.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}/enrollments")]
    public async Task<ActionResult<IEnumerable<EnrollmentResponseDto>>> GetStudentEnrollments(int id)
    {
        var student = await _context.Students.FindAsync(id);
        if (student == null)
            return NotFound();

        var enrollments = await _context.Enrollments
            .Include(e => e.Student).ThenInclude(s => s.User)
            .Include(e => e.Course)
            .Where(e => e.StudentId == id)
            .Select(e => new EnrollmentResponseDto(
                e.Id,
                e.StudentId,
                e.Student.User.FullName,
                e.Student.StudentNumber,
                e.CourseId,
                e.Course.Code,
                e.Course.Name,
                e.Status,
                e.EnrollmentDate,
                e.CompletionDate,
                e.Notes
            ))
            .ToListAsync();

        return Ok(enrollments);
    }

    [HttpGet("{id}/progress")]
    public async Task<ActionResult<IEnumerable<StudentProgressDto>>> GetStudentProgress(int id)
    {
        var student = await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student == null)
            return NotFound();

        var enrollments = await _context.Enrollments
            .Include(e => e.Course)
                .ThenInclude(c => c.Assessments)
            .Where(e => e.StudentId == id && e.Status == EnrollmentStatus.Approved)
            .ToListAsync();

        var progressReports = new List<StudentProgressDto>();

        foreach (var enrollment in enrollments)
        {
            var grades = await _context.Grades
                .Include(g => g.Assessment)
                .Where(g => g.StudentId == id && g.Assessment.CourseId == enrollment.CourseId)
                .ToListAsync();

            var assessmentGrades = enrollment.Course.Assessments.Select(a =>
            {
                var grade = grades.FirstOrDefault(g => g.AssessmentId == a.Id);
                return new AssessmentGradeDto(
                    a.Id,
                    a.Title,
                    a.Type.ToString(),
                    a.MaxScore,
                    grade?.Score,
                    a.Weight,
                    grade?.Feedback,
                    grade?.GradedAt
                );
            }).ToList();

            var totalWeight = enrollment.Course.Assessments.Sum(a => a.Weight);
            var earnedWeightedScore = grades.Sum(g =>
            {
                var assessment = enrollment.Course.Assessments.First(a => a.Id == g.AssessmentId);
                return (g.Score / assessment.MaxScore) * assessment.Weight;
            });

            var overallPercentage = totalWeight > 0 ? (earnedWeightedScore / totalWeight) * 100 : 0;

            progressReports.Add(new StudentProgressDto(
                student.Id,
                student.User.FullName,
                enrollment.CourseId,
                enrollment.Course.Name,
                assessmentGrades,
                overallPercentage,
                GetLetterGrade(overallPercentage)
            ));
        }

        return Ok(progressReports);
    }

    private static string BCryptHashPassword(string password)
    {
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(password + "_hashed"));
    }

    private static string GetLetterGrade(decimal percentage) => percentage switch
    {
        >= 90 => "A",
        >= 80 => "B",
        >= 70 => "C",
        >= 60 => "D",
        _ => "F"
    };
}
