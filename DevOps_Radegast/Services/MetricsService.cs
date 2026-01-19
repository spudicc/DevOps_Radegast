using Prometheus;

namespace DevOps_Radegast.Services;

public class MetricsService
{
    // Counters - track cumulative values
    private readonly Counter _enrollmentCounter = Metrics.CreateCounter(
        "radegast_enrollments_total",
        "Total number of student enrollments",
        new CounterConfiguration
        {
            LabelNames = new[] { "course_code" }
        });

    private readonly Counter _gradeSubmissionCounter = Metrics.CreateCounter(
        "radegast_grades_submitted_total",
        "Total number of grades submitted",
        new CounterConfiguration
        {
            LabelNames = new[] { "course_code", "assessment_type" }
        });

    private readonly Counter _courseCreationCounter = Metrics.CreateCounter(
        "radegast_courses_created_total",
        "Total number of courses created");

    // Gauges - track current values
    private readonly Gauge _activeStudentsGauge = Metrics.CreateGauge(
        "radegast_active_students",
        "Current number of active students");

    private readonly Gauge _activeCoursesGauge = Metrics.CreateGauge(
        "radegast_active_courses",
        "Current number of active courses");

    // Histograms - track distributions
    private readonly Histogram _gradePercentageHistogram = Metrics.CreateHistogram(
        "radegast_grade_percentage",
        "Distribution of grade percentages",
        new HistogramConfiguration
        {
            Buckets = new[] { 0.0, 10.0, 20.0, 30.0, 40.0, 50.0, 60.0, 70.0, 80.0, 90.0, 100.0 }
        });

    public void TrackStudentEnrollment(string courseCode)
    {
        _enrollmentCounter.WithLabels(courseCode).Inc();
    }

    public void TrackGradeSubmission(string courseCode, string assessmentType, decimal score, decimal maxScore)
    {
        _gradeSubmissionCounter.WithLabels(courseCode, assessmentType).Inc();

        var percentage = maxScore > 0 ? (double)(score / maxScore * 100) : 0;
        _gradePercentageHistogram.Observe(percentage);
    }

    public void TrackCourseCreation()
    {
        _courseCreationCounter.Inc();
    }

    public void SetActiveStudents(int count)
    {
        _activeStudentsGauge.Set(count);
    }

    public void SetActiveCourses(int count)
    {
        _activeCoursesGauge.Set(count);
    }
}
