namespace DevOps_Radegast.DTOs;

public record CreateScheduleDto(
    int CourseId,
    DayOfWeek DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    string? Room,
    DateTime EffectiveFrom,
    DateTime? EffectiveUntil
);

public record UpdateScheduleDto(
    DayOfWeek? DayOfWeek,
    TimeSpan? StartTime,
    TimeSpan? EndTime,
    string? Room,
    DateTime? EffectiveFrom,
    DateTime? EffectiveUntil
);

public record ScheduleResponseDto(
    int Id,
    int CourseId,
    string CourseCode,
    string CourseName,
    DayOfWeek DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    string? Room,
    DateTime EffectiveFrom,
    DateTime? EffectiveUntil
);
