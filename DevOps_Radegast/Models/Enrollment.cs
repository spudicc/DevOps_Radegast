namespace DevOps_Radegast.Models;

public enum EnrollmentStatus
{
    Pending,
    Approved,
    Rejected,
    Withdrawn,
    Completed
}

public class Enrollment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Pending;
    public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow;
    public DateTime? CompletionDate { get; set; }
    public string? Notes { get; set; }
}
