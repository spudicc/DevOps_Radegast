namespace DevOps_Radegast.DTOs;

public record CreateTeacherDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string EmployeeNumber,
    string? Department,
    string? Specialization
);

public record UpdateTeacherDto(
    string? Email,
    string? FirstName,
    string? LastName,
    string? Department,
    string? Specialization,
    bool? IsActive
);

public record TeacherResponseDto(
    int Id,
    int UserId,
    string Email,
    string FirstName,
    string LastName,
    string FullName,
    string EmployeeNumber,
    string? Department,
    DateTime HireDate,
    string? Specialization,
    bool IsActive
);
