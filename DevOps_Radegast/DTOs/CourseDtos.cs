using DevOps_Radegast.Models;

namespace DevOps_Radegast.DTOs;

public record CreateCourseDto(
    string Code,
    string Name,
    string? Description,
    int Credits,
    int? TeacherId,
    int MaxEnrollment = 30
);

public record UpdateCourseDto(
    string? Code,
    string? Name,
    string? Description,
    int? Credits,
    int? TeacherId,
    int? MaxEnrollment,
    CourseStatus? Status
);

public record CourseResponseDto(
    int Id,
    string Code,
    string Name,
    string? Description,
    int Credits,
    int? TeacherId,
    string? TeacherName,
    int MaxEnrollment,
    int CurrentEnrollment,
    CourseStatus Status,
    DateTime CreatedAt
);

public record CourseDetailDto(
    int Id,
    string Code,
    string Name,
    string? Description,
    int Credits,
    TeacherResponseDto? Teacher,
    int MaxEnrollment,
    int CurrentEnrollment,
    CourseStatus Status,
    DateTime CreatedAt,
    List<ScheduleResponseDto> Schedules,
    List<CoursePrerequisiteDto> Prerequisites
);

public record CoursePrerequisiteDto(
    int Id,
    int PrerequisiteCourseId,
    string PrerequisiteCode,
    string PrerequisiteName,
    decimal? MinimumGrade
);

public record AddPrerequisiteDto(
    int PrerequisiteCourseId,
    decimal? MinimumGrade
);
