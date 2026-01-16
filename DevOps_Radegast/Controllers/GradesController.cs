using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Data;
using DevOps_Radegast.Models;
using DevOps_Radegast.DTOs;

namespace DevOps_Radegast.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GradesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public GradesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GradeResponseDto>>> GetGrades(
        [FromQuery] int? studentId = null,
        [FromQuery] int? courseId = null)
    {
        var query = _context.Grades
            .Include(g => g.Student).ThenInclude(s => s.User)
            .Include(g => g.Assessment).ThenInclude(a => a.Course)
            .Include(g => g.GradedByTeacher).ThenInclude(t => t!.User)
            .AsQueryable();

        if (studentId.HasValue)
            query = query.Where(g => g.StudentId == studentId);

        if (courseId.HasValue)
            query = query.Where(g => g.Assessment.CourseId == courseId);

        var grades = await query
            .Select(g => new GradeResponseDto(
                g.Id,
                g.StudentId,
                g.Student.User.FullName,
                g.AssessmentId,
                g.Assessment.Title,
                g.Assessment.CourseId,
                g.Assessment.Course.Code,
                g.Score,
                g.Assessment.MaxScore,
                g.Assessment.MaxScore > 0 ? (g.Score / g.Assessment.MaxScore) * 100 : 0,
                g.Feedback,
                g.GradedAt,
                g.GradedByTeacherId,
                g.GradedByTeacher != null ? g.GradedByTeacher.User.FullName : null
            ))
            .ToListAsync();

        return Ok(grades);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<GradeResponseDto>> GetGrade(int id)
    {
        var grade = await _context.Grades
            .Include(g => g.Student).ThenInclude(s => s.User)
            .Include(g => g.Assessment).ThenInclude(a => a.Course)
            .Include(g => g.GradedByTeacher).ThenInclude(t => t!.User)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grade == null)
            return NotFound();

        return Ok(new GradeResponseDto(
            grade.Id,
            grade.StudentId,
            grade.Student.User.FullName,
            grade.AssessmentId,
            grade.Assessment.Title,
            grade.Assessment.CourseId,
            grade.Assessment.Course.Code,
            grade.Score,
            grade.Assessment.MaxScore,
            grade.Assessment.MaxScore > 0 ? (grade.Score / grade.Assessment.MaxScore) * 100 : 0,
            grade.Feedback,
            grade.GradedAt,
            grade.GradedByTeacherId,
            grade.GradedByTeacher != null ? grade.GradedByTeacher.User.FullName : null
        ));
    }

    [HttpPost]
    public async Task<ActionResult<GradeResponseDto>> CreateGrade(CreateGradeDto dto)
    {
        var student = await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == dto.StudentId);
        if (student == null)
            return BadRequest("Student not found");

        var assessment = await _context.Assessments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.Id == dto.AssessmentId);
        if (assessment == null)
            return BadRequest("Assessment not found");

        var isEnrolled = await _context.Enrollments
            .AnyAsync(e =>
                e.StudentId == dto.StudentId &&
                e.CourseId == assessment.CourseId &&
                e.Status == EnrollmentStatus.Approved);
        if (!isEnrolled)
            return BadRequest("Student is not enrolled in this course");

        if (await _context.Grades.AnyAsync(g => g.StudentId == dto.StudentId && g.AssessmentId == dto.AssessmentId))
            return BadRequest("Grade already exists for this student and assessment");

        if (dto.Score < 0 || dto.Score > assessment.MaxScore)
            return BadRequest($"Score must be between 0 and {assessment.MaxScore}");

        Teacher? gradedByTeacher = null;
        if (dto.GradedByTeacherId.HasValue)
        {
            gradedByTeacher = await _context.Teachers
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == dto.GradedByTeacherId);
            if (gradedByTeacher == null)
                return BadRequest("Teacher not found");
        }

        var grade = new Grade
        {
            StudentId = dto.StudentId,
            AssessmentId = dto.AssessmentId,
            Score = dto.Score,
            Feedback = dto.Feedback,
            GradedByTeacherId = dto.GradedByTeacherId
        };

        _context.Grades.Add(grade);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetGrade), new { id = grade.Id },
            new GradeResponseDto(
                grade.Id,
                grade.StudentId,
                student.User.FullName,
                grade.AssessmentId,
                assessment.Title,
                assessment.CourseId,
                assessment.Course.Code,
                grade.Score,
                assessment.MaxScore,
                assessment.MaxScore > 0 ? (grade.Score / assessment.MaxScore) * 100 : 0,
                grade.Feedback,
                grade.GradedAt,
                grade.GradedByTeacherId,
                gradedByTeacher?.User.FullName
            ));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateGrade(int id, UpdateGradeDto dto)
    {
        var grade = await _context.Grades
            .Include(g => g.Assessment)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grade == null)
            return NotFound();

        if (dto.Score.HasValue)
        {
            if (dto.Score < 0 || dto.Score > grade.Assessment.MaxScore)
                return BadRequest($"Score must be between 0 and {grade.Assessment.MaxScore}");
            grade.Score = dto.Score.Value;
        }

        if (dto.Feedback != null)
            grade.Feedback = dto.Feedback;

        grade.GradedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteGrade(int id)
    {
        var grade = await _context.Grades.FindAsync(id);
        if (grade == null)
            return NotFound();

        _context.Grades.Remove(grade);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
