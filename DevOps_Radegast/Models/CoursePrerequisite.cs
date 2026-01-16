namespace DevOps_Radegast.Models;

public class CoursePrerequisite
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int PrerequisiteCourseId { get; set; }
    public Course PrerequisiteCourse { get; set; } = null!;
    public decimal? MinimumGrade { get; set; }
}
