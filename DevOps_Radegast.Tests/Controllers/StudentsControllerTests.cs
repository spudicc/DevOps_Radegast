using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using DevOps_Radegast.Controllers;
using DevOps_Radegast.DTOs;
using DevOps_Radegast.Models;

namespace DevOps_Radegast.Tests.Controllers;

public class StudentsControllerTests
{
    [Fact]
    public async Task GetStudents_ReturnsEmptyList_WhenNoStudentsExist()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var controller = new StudentsController(context);

        // Act
        var result = await controller.GetStudents();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var students = okResult.Value.Should().BeAssignableTo<IEnumerable<StudentResponseDto>>().Subject;
        students.Should().BeEmpty();
    }

    [Fact]
    public async Task GetStudents_ReturnsAllActiveStudents()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user1 = new User { Email = "student1@test.com", PasswordHash = "hash", FirstName = "Johhny", LastName = "Foe", Role = UserRole.Student, IsActive = true };
        var user2 = new User { Email = "student2@test.com", PasswordHash = "hash", FirstName = "Jane", LastName = "Doe", Role = UserRole.Student, IsActive = true };
        context.Users.AddRange(user1, user2);
        await context.SaveChangesAsync();

        var student1 = new Student { UserId = user1.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        var student2 = new Student { UserId = user2.Id, StudentNumber = "S002", EnrollmentDate = DateTime.UtcNow };
        context.Students.AddRange(student1, student2);
        await context.SaveChangesAsync();

        var controller = new StudentsController(context);

        // Act
        var result = await controller.GetStudents();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var students = okResult.Value.Should().BeAssignableTo<IEnumerable<StudentResponseDto>>().Subject;
        students.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetStudent_ReturnsNotFound_WhenStudentDoesNotExist()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var controller = new StudentsController(context);

        // Act
        var result = await controller.GetStudent(999);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetStudent_ReturnsStudent_WhenExists()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow, Program = "Computer Science" };
        context.Students.Add(student);
        await context.SaveChangesAsync();

        var controller = new StudentsController(context);

        // Act
        var result = await controller.GetStudent(student.Id);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedStudent = okResult.Value.Should().BeOfType<StudentResponseDto>().Subject;
        returnedStudent.StudentNumber.Should().Be("S001");
        returnedStudent.Program.Should().Be("Computer Science");
    }

    [Fact]
    public async Task CreateStudent_ReturnsCreatedStudent()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var controller = new StudentsController(context);
        var dto = new CreateStudentDto(
            Email: "newstudent@test.com",
            Password: "password123",
            FirstName: "New",
            LastName: "Student",
            StudentNumber: "S003",
            Program: "Engineering",
            YearLevel: 1
        );

        // Act
        var result = await controller.CreateStudent(dto);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        var student = createdResult.Value.Should().BeOfType<StudentResponseDto>().Subject;
        student.Email.Should().Be("newstudent@test.com");
        student.StudentNumber.Should().Be("S003");
        student.Program.Should().Be("Engineering");
    }

    [Fact]
    public async Task CreateStudent_ReturnsBadRequest_WhenEmailExists()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var existingUser = new User { Email = "existing@test.com", PasswordHash = "hash", FirstName = "Existing", LastName = "User", Role = UserRole.Student };
        context.Users.Add(existingUser);
        await context.SaveChangesAsync();

        var controller = new StudentsController(context);
        var dto = new CreateStudentDto(
            Email: "existing@test.com",
            Password: "password123",
            FirstName: "New",
            LastName: "Student",
            StudentNumber: "S003",
            Program: null,
            YearLevel: null
        );

        // Act
        var result = await controller.CreateStudent(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UpdateStudent_ReturnsNoContent_WhenSuccessful()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);
        await context.SaveChangesAsync();

        var controller = new StudentsController(context);
        var dto = new UpdateStudentDto(
            Email: null,
            FirstName: "Updated",
            LastName: null,
            Program: "New Program",
            YearLevel: 2,
            IsActive: null
        );

        // Act
        var result = await controller.UpdateStudent(student.Id, dto);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        // Verify update
        var updatedStudent = await context.Students.FindAsync(student.Id);
        updatedStudent!.Program.Should().Be("New Program");
        updatedStudent.YearLevel.Should().Be(2);
    }

    [Fact]
    public async Task DeleteStudent_SetsIsActiveToFalse()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student, IsActive = true };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);
        await context.SaveChangesAsync();

        var controller = new StudentsController(context);

        // Act
        var result = await controller.DeleteStudent(student.Id);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        // Verify soft delete
        var deletedUser = await context.Users.FindAsync(user.Id);
        deletedUser!.IsActive.Should().BeFalse();
    }
}
