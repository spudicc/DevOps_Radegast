using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Data;
using DevOps_Radegast.Models;
using DevOps_Radegast.DTOs;

namespace DevOps_Radegast.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssessmentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AssessmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AssessmentResponseDto>>> GetAssessments([FromQuery] int? courseId = null)
    {
        var query = _context.Assessments
            .Include(a => a.Course)
            .AsQueryable();

        if (courseId.HasValue)
            query = query.Where(a => a.CourseId == courseId);

        var assessments = await query
            .Select(a => new AssessmentResponseDto(
                a.Id,
                a.CourseId,
                a.Course.Code,
                a.Course.Name,
                a.Title,
                a.Description,
                a.Type,
                a.MaxScore,
                a.Weight,
                a.DueDate,
                a.CreatedAt
            ))
            .ToListAsync();

        return Ok(assessments);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<AssessmentResponseDto>> GetAssessment(int id)
    {
        var assessment = await _context.Assessments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (assessment == null)
            return NotFound();

        return Ok(new AssessmentResponseDto(
            assessment.Id,
            assessment.CourseId,
            assessment.Course.Code,
            assessment.Course.Name,
            assessment.Title,
            assessment.Description,
            assessment.Type,
            assessment.MaxScore,
            assessment.Weight,
            assessment.DueDate,
            assessment.CreatedAt
        ));
    }

    [HttpPost]
    public async Task<ActionResult<AssessmentResponseDto>> CreateAssessment(CreateAssessmentDto dto)
    {
        var course = await _context.Courses.FindAsync(dto.CourseId);
        if (course == null)
            return BadRequest("Course not found");

        if (dto.MaxScore <= 0)
            return BadRequest("Max score must be greater than 0");

        if (dto.Weight < 0 || dto.Weight > 100)
            return BadRequest("Weight must be between 0 and 100");

        var currentTotalWeight = await _context.Assessments
            .Where(a => a.CourseId == dto.CourseId)
            .SumAsync(a => a.Weight);

        if (currentTotalWeight + dto.Weight > 100)
            return BadRequest($"Total weight would exceed 100%. Current total: {currentTotalWeight}%");

        var assessment = new Assessment
        {
            CourseId = dto.CourseId,
            Title = dto.Title,
            Description = dto.Description,
            Type = dto.Type,
            MaxScore = dto.MaxScore,
            Weight = dto.Weight,
            DueDate = dto.DueDate
        };

        _context.Assessments.Add(assessment);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAssessment), new { id = assessment.Id },
            new AssessmentResponseDto(
                assessment.Id,
                assessment.CourseId,
                course.Code,
                course.Name,
                assessment.Title,
                assessment.Description,
                assessment.Type,
                assessment.MaxScore,
                assessment.Weight,
                assessment.DueDate,
                assessment.CreatedAt
            ));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAssessment(int id, UpdateAssessmentDto dto)
    {
        var assessment = await _context.Assessments.FindAsync(id);
        if (assessment == null)
            return NotFound();

        if (dto.MaxScore.HasValue && dto.MaxScore <= 0)
            return BadRequest("Max score must be greater than 0");

        if (dto.Weight.HasValue)
        {
            if (dto.Weight < 0 || dto.Weight > 100)
                return BadRequest("Weight must be between 0 and 100");

            var currentTotalWeight = await _context.Assessments
                .Where(a => a.CourseId == assessment.CourseId && a.Id != id)
                .SumAsync(a => a.Weight);

            if (currentTotalWeight + dto.Weight > 100)
                return BadRequest($"Total weight would exceed 100%. Current total (excluding this): {currentTotalWeight}%");
        }

        if (dto.Title != null) assessment.Title = dto.Title;
        if (dto.Description != null) assessment.Description = dto.Description;
        if (dto.Type.HasValue) assessment.Type = dto.Type.Value;
        if (dto.MaxScore.HasValue) assessment.MaxScore = dto.MaxScore.Value;
        if (dto.Weight.HasValue) assessment.Weight = dto.Weight.Value;
        if (dto.DueDate.HasValue) assessment.DueDate = dto.DueDate;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAssessment(int id)
    {
        var assessment = await _context.Assessments
            .Include(a => a.Grades)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (assessment == null)
            return NotFound();

        if (assessment.Grades.Any())
            return BadRequest("Cannot delete assessment with existing grades");

        _context.Assessments.Remove(assessment);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}/grades")]
    public async Task<ActionResult<IEnumerable<GradeResponseDto>>> GetAssessmentGrades(int id)
    {
        var assessment = await _context.Assessments.FindAsync(id);
        if (assessment == null)
            return NotFound();

        var grades = await _context.Grades
            .Include(g => g.Student).ThenInclude(s => s.User)
            .Include(g => g.Assessment).ThenInclude(a => a.Course)
            .Include(g => g.GradedByTeacher).ThenInclude(t => t!.User)
            .Where(g => g.AssessmentId == id)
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
}
