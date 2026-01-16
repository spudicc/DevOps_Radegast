namespace DevOps_Radegast.Models;

public enum CourseStatus
{
    Active,
    Inactive,
    Archived
}

public class Course
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Credits { get; set; }
    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }
    public int MaxEnrollment { get; set; } = 30;
    public CourseStatus Status { get; set; } = CourseStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
    public ICollection<Assessment> Assessments { get; set; } = new List<Assessment>();
    public ICollection<CoursePrerequisite> Prerequisites { get; set; } = new List<CoursePrerequisite>();
}
