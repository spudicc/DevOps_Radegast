using DevOps_Radegast.Models;

namespace DevOps_Radegast.DTOs;

public record CreateUserDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    UserRole Role
);

public record UpdateUserDto(
    string? Email,
    string? FirstName,
    string? LastName,
    bool? IsActive
);

public record UserResponseDto(
    int Id,
    string Email,
    string FirstName,
    string LastName,
    string FullName,
    UserRole Role,
    DateTime CreatedAt,
    bool IsActive
);
