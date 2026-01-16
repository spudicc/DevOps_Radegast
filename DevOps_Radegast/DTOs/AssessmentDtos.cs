using DevOps_Radegast.Models;

namespace DevOps_Radegast.DTOs;

public record CreateAssessmentDto(
    int CourseId,
    string Title,
    string? Description,
    AssessmentType Type,
    decimal MaxScore,
    decimal Weight,
    DateTime? DueDate
);

public record UpdateAssessmentDto(
    string? Title,
    string? Description,
    AssessmentType? Type,
    decimal? MaxScore,
    decimal? Weight,
    DateTime? DueDate
);

public record AssessmentResponseDto(
    int Id,
    int CourseId,
    string CourseCode,
    string CourseName,
    string Title,
    string? Description,
    AssessmentType Type,
    decimal MaxScore,
    decimal Weight,
    DateTime? DueDate,
    DateTime CreatedAt
);
