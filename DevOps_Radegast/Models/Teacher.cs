namespace DevOps_Radegast.Models;

public class Teacher
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string EmployeeNumber { get; set; } = string.Empty;
    public string? Department { get; set; }
    public DateTime HireDate { get; set; }
    public string? Specialization { get; set; }

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
