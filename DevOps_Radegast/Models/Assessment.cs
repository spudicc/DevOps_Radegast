namespace DevOps_Radegast.Models;

public enum AssessmentType
{
    Assignment,
    Quiz,
    Exam,
    Project,
    Participation
}

public class Assessment
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public AssessmentType Type { get; set; }
    public decimal MaxScore { get; set; }
    public decimal Weight { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Grade> Grades { get; set; } = new List<Grade>();
}
