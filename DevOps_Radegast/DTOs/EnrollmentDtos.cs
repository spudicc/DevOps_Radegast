using DevOps_Radegast.Models;

namespace DevOps_Radegast.DTOs;

public record CreateEnrollmentDto(
    int StudentId,
    int CourseId,
    string? Notes
);

public record UpdateEnrollmentStatusDto(
    EnrollmentStatus Status,
    string? Notes
);

public record EnrollmentResponseDto(
    int Id,
    int StudentId,
    string StudentName,
    string StudentNumber,
    int CourseId,
    string CourseCode,
    string CourseName,
    EnrollmentStatus Status,
    DateTime EnrollmentDate,
    DateTime? CompletionDate,
    string? Notes
);
