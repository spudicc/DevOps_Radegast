namespace DevOps_Radegast.DTOs;

public record CreateGradeDto(
    int StudentId,
    int AssessmentId,
    decimal Score,
    string? Feedback,
    int? GradedByTeacherId
);

public record UpdateGradeDto(
    decimal? Score,
    string? Feedback
);

public record GradeResponseDto(
    int Id,
    int StudentId,
    string StudentName,
    int AssessmentId,
    string AssessmentTitle,
    int CourseId,
    string CourseCode,
    decimal Score,
    decimal MaxScore,
    decimal Percentage,
    string? Feedback,
    DateTime GradedAt,
    int? GradedByTeacherId,
    string? GradedByTeacherName
);
