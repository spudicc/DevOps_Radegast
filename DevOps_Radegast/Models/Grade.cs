namespace DevOps_Radegast.Models;

public class Grade
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int AssessmentId { get; set; }
    public Assessment Assessment { get; set; } = null!;
    public decimal Score { get; set; }
    public string? Feedback { get; set; }
    public DateTime GradedAt { get; set; } = DateTime.UtcNow;
    public int? GradedByTeacherId { get; set; }
    public Teacher? GradedByTeacher { get; set; }

    public decimal Percentage => Assessment?.MaxScore > 0 ? (Score / Assessment.MaxScore) * 100 : 0;
}
