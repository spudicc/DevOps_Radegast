using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using DevOps_Radegast.Controllers;
using DevOps_Radegast.DTOs;
using DevOps_Radegast.Models;

namespace DevOps_Radegast.Tests.Controllers;

public class TeachersControllerTests
{
    [Fact]
    public async Task GetTeachers_ReturnsEmptyList_WhenNoTeachersExist()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var controller = new TeachersController(context);

        // Act
        var result = await controller.GetTeachers();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var teachers = okResult.Value.Should().BeAssignableTo<IEnumerable<TeacherResponseDto>>().Subject;
        teachers.Should().BeEmpty();
    }

    [Fact]
    public async Task GetTeacher_ReturnsTeacher_WhenExists()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "teacher@test.com", PasswordHash = "hash", FirstName = "Prof", LastName = "Smith", Role = UserRole.Teacher };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var teacher = new Teacher { UserId = user.Id, EmployeeNumber = "T001", Department = "Computer Science", HireDate = DateTime.UtcNow };
        context.Teachers.Add(teacher);
        await context.SaveChangesAsync();

        var controller = new TeachersController(context);

        // Act
        var result = await controller.GetTeacher(teacher.Id);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedTeacher = okResult.Value.Should().BeOfType<TeacherResponseDto>().Subject;
        returnedTeacher.EmployeeNumber.Should().Be("T001");
        returnedTeacher.Department.Should().Be("Computer Science");
    }

    [Fact]
    public async Task CreateTeacher_ReturnsCreatedTeacher()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var controller = new TeachersController(context);
        var dto = new CreateTeacherDto(
            Email: "newteacher@test.com",
            Password: "password123",
            FirstName: "New",
            LastName: "Teacher",
            EmployeeNumber: "T002",
            Department: "Mathematics",
            Specialization: "Algebra"
        );

        // Act
        var result = await controller.CreateTeacher(dto);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        var teacher = createdResult.Value.Should().BeOfType<TeacherResponseDto>().Subject;
        teacher.Email.Should().Be("newteacher@test.com");
        teacher.EmployeeNumber.Should().Be("T002");
        teacher.Department.Should().Be("Mathematics");
    }

    [Fact]
    public async Task CreateTeacher_ReturnsBadRequest_WhenEmployeeNumberExists()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var existingUser = new User { Email = "existing@test.com", PasswordHash = "hash", FirstName = "Existing", LastName = "Teacher", Role = UserRole.Teacher };
        context.Users.Add(existingUser);
        await context.SaveChangesAsync();

        var existingTeacher = new Teacher { UserId = existingUser.Id, EmployeeNumber = "T001", HireDate = DateTime.UtcNow };
        context.Teachers.Add(existingTeacher);
        await context.SaveChangesAsync();

        var controller = new TeachersController(context);
        var dto = new CreateTeacherDto(
            Email: "new@test.com",
            Password: "password123",
            FirstName: "New",
            LastName: "Teacher",
            EmployeeNumber: "T001",
            Department: null,
            Specialization: null
        );

        // Act
        var result = await controller.CreateTeacher(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetTeacherCourses_ReturnsCourses_WhenTeacherHasCourses()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = new User { Email = "teacher@test.com", PasswordHash = "hash", FirstName = "Prof", LastName = "Smith", Role = UserRole.Teacher };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var teacher = new Teacher { UserId = user.Id, EmployeeNumber = "T001", HireDate = DateTime.UtcNow };
        context.Teachers.Add(teacher);
        await context.SaveChangesAsync();

        var course = new Course { Code = "CS101", Name = "Intro to Programming", Credits = 3, TeacherId = teacher.Id };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var controller = new TeachersController(context);

        // Act
        var result = await controller.GetTeacherCourses(teacher.Id);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var courses = okResult.Value.Should().BeAssignableTo<IEnumerable<CourseResponseDto>>().Subject;
        courses.Should().HaveCount(1);
        courses.First().Code.Should().Be("CS101");
    }
}
