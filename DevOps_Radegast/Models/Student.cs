namespace DevOps_Radegast.Models;

public class Student
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string StudentNumber { get; set; } = string.Empty;
    public DateTime EnrollmentDate { get; set; }
    public string? Program { get; set; }
    public int? YearLevel { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Grade> Grades { get; set; } = new List<Grade>();
}
