using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Data;
using DevOps_Radegast.Models;
using DevOps_Radegast.DTOs;

namespace DevOps_Radegast.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EnrollmentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EnrollmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EnrollmentResponseDto>>> GetEnrollments(
        [FromQuery] EnrollmentStatus? status = null)
    {
        var query = _context.Enrollments
            .Include(e => e.Student).ThenInclude(s => s.User)
            .Include(e => e.Course)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(e => e.Status == status);

        var enrollments = await query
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

    [HttpGet("{id}")]
    public async Task<ActionResult<EnrollmentResponseDto>> GetEnrollment(int id)
    {
        var enrollment = await _context.Enrollments
            .Include(e => e.Student).ThenInclude(s => s.User)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (enrollment == null)
            return NotFound();

        return Ok(new EnrollmentResponseDto(
            enrollment.Id,
            enrollment.StudentId,
            enrollment.Student.User.FullName,
            enrollment.Student.StudentNumber,
            enrollment.CourseId,
            enrollment.Course.Code,
            enrollment.Course.Name,
            enrollment.Status,
            enrollment.EnrollmentDate,
            enrollment.CompletionDate,
            enrollment.Notes
        ));
    }

    [HttpPost]
    public async Task<ActionResult<EnrollmentResponseDto>> CreateEnrollment(CreateEnrollmentDto dto)
    {
        var student = await _context.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == dto.StudentId);
        if (student == null)
            return BadRequest("Student not found");

        var course = await _context.Courses
            .Include(c => c.Enrollments)
            .Include(c => c.Prerequisites)
            .FirstOrDefaultAsync(c => c.Id == dto.CourseId);
        if (course == null)
            return BadRequest("Course not found");

        if (course.Status != CourseStatus.Active)
            return BadRequest("Course is not active");

        if (await _context.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId && e.CourseId == dto.CourseId &&
            e.Status != EnrollmentStatus.Withdrawn && e.Status != EnrollmentStatus.Rejected))
            return BadRequest("Student is already enrolled in this course");

        var currentEnrollment = course.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved);
        if (currentEnrollment >= course.MaxEnrollment)
            return BadRequest("Course is full");

        var prerequisiteCheck = await CheckPrerequisites(dto.StudentId, course);
        if (!prerequisiteCheck.Success)
            return BadRequest(prerequisiteCheck.Message);

        var enrollment = new Enrollment
        {
            StudentId = dto.StudentId,
            CourseId = dto.CourseId,
            Notes = dto.Notes,
            Status = EnrollmentStatus.Pending
        };

        _context.Enrollments.Add(enrollment);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetEnrollment), new { id = enrollment.Id },
            new EnrollmentResponseDto(
                enrollment.Id,
                enrollment.StudentId,
                student.User.FullName,
                student.StudentNumber,
                enrollment.CourseId,
                course.Code,
                course.Name,
                enrollment.Status,
                enrollment.EnrollmentDate,
                enrollment.CompletionDate,
                enrollment.Notes
            ));
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateEnrollmentStatus(int id, UpdateEnrollmentStatusDto dto)
    {
        var enrollment = await _context.Enrollments
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (enrollment == null)
            return NotFound();

        if (dto.Status == EnrollmentStatus.Approved)
        {
            var currentEnrollment = await _context.Enrollments
                .CountAsync(e => e.CourseId == enrollment.CourseId && e.Status == EnrollmentStatus.Approved);
            if (currentEnrollment >= enrollment.Course.MaxEnrollment)
                return BadRequest("Course is full");
        }

        enrollment.Status = dto.Status;
        if (dto.Notes != null) enrollment.Notes = dto.Notes;

        if (dto.Status == EnrollmentStatus.Completed)
            enrollment.CompletionDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> WithdrawEnrollment(int id)
    {
        var enrollment = await _context.Enrollments.FindAsync(id);
        if (enrollment == null)
            return NotFound();

        if (enrollment.Status == EnrollmentStatus.Completed)
            return BadRequest("Cannot withdraw from a completed course");

        enrollment.Status = EnrollmentStatus.Withdrawn;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<(bool Success, string Message)> CheckPrerequisites(int studentId, Course course)
    {
        if (!course.Prerequisites.Any())
            return (true, string.Empty);

        foreach (var prereq in course.Prerequisites)
        {
            var completedEnrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseId == prereq.PrerequisiteCourseId &&
                    e.Status == EnrollmentStatus.Completed);

            if (completedEnrollment == null)
            {
                var prereqCourse = await _context.Courses.FindAsync(prereq.PrerequisiteCourseId);
                return (false, $"Prerequisite not met: {prereqCourse?.Code} - {prereqCourse?.Name}");
            }

            if (prereq.MinimumGrade.HasValue)
            {
                var grades = await _context.Grades
                    .Include(g => g.Assessment)
                    .Where(g => g.StudentId == studentId && g.Assessment.CourseId == prereq.PrerequisiteCourseId)
                    .ToListAsync();

                var courseAssessments = await _context.Assessments
                    .Where(a => a.CourseId == prereq.PrerequisiteCourseId)
                    .ToListAsync();

                var totalWeight = courseAssessments.Sum(a => a.Weight);
                var earnedWeightedScore = grades.Sum(g =>
                {
                    var assessment = courseAssessments.First(a => a.Id == g.AssessmentId);
                    return (g.Score / assessment.MaxScore) * assessment.Weight;
                });

                var overallPercentage = totalWeight > 0 ? (earnedWeightedScore / totalWeight) * 100 : 0;

                if (overallPercentage < prereq.MinimumGrade)
                {
                    var prereqCourse = await _context.Courses.FindAsync(prereq.PrerequisiteCourseId);
                    return (false, $"Minimum grade not met for {prereqCourse?.Code}. Required: {prereq.MinimumGrade}%, Achieved: {overallPercentage:F2}%");
                }
            }
        }

        return (true, string.Empty);
    }
}
