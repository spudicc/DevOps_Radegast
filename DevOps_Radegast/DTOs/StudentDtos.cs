namespace DevOps_Radegast.DTOs;

public record CreateStudentDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string StudentNumber,
    string? Program,
    int? YearLevel
);

public record UpdateStudentDto(
    string? Email,
    string? FirstName,
    string? LastName,
    string? Program,
    int? YearLevel,
    bool? IsActive
);

public record StudentResponseDto(
    int Id,
    int UserId,
    string Email,
    string FirstName,
    string LastName,
    string FullName,
    string StudentNumber,
    DateTime EnrollmentDate,
    string? Program,
    int? YearLevel,
    bool IsActive
);

public record StudentProgressDto(
    int StudentId,
    string StudentName,
    int CourseId,
    string CourseName,
    List<AssessmentGradeDto> Grades,
    decimal OverallPercentage,
    string OverallGrade
);

public record AssessmentGradeDto(
    int AssessmentId,
    string Title,
    string Type,
    decimal MaxScore,
    decimal? Score,
    decimal Weight,
    string? Feedback,
    DateTime? GradedAt
);
