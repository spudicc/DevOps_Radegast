using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using DevOps_Radegast.Controllers;
using DevOps_Radegast.DTOs;
using DevOps_Radegast.Models;

namespace DevOps_Radegast.Tests.Controllers;

public class CoursesControllerTests
{
    [Fact]
    public async Task GetCourses_ReturnsAllActiveCourses()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        // Create a teacher for the courses
        var user = new User { Email = "teacher@test.com", PasswordHash = "hash", FirstName = "Prof", LastName = "Smith", Role = UserRole.Teacher };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var teacher = new Teacher { UserId = user.Id, EmployeeNumber = "T001", HireDate = DateTime.UtcNow };
        context.Teachers.Add(teacher);
        await context.SaveChangesAsync();

        var course1 = new Course { Code = "CS101", Name = "Intro to Programming", Credits = 3, Status = CourseStatus.Active, TeacherId = teacher.Id };
        var course2 = new Course { Code = "CS102", Name = "Data Structures", Credits = 3, Status = CourseStatus.Active, TeacherId = teacher.Id };
        var archivedCourse = new Course { Code = "CS100", Name = "Old Course", Credits = 3, Status = CourseStatus.Archived, TeacherId = teacher.Id };
        context.Courses.AddRange(course1, course2, archivedCourse);
        await context.SaveChangesAsync();

        var controller = new CoursesController(context);

        // Act
        var result = await controller.GetCourses(includeArchived: false);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var courses = okResult.Value.Should().BeAssignableTo<IEnumerable<CourseResponseDto>>().Subject;
        courses.Should().HaveCount(2);
        courses.Should().NotContain(c => c.Code == "CS100");
    }

    [Fact]
    public async Task GetCourses_IncludesArchivedCourses_WhenRequested()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        // Create a teacher for the courses
        var user = new User { Email = "teacher@test.com", PasswordHash = "hash", FirstName = "Prof", LastName = "Smith", Role = UserRole.Teacher };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var teacher = new Teacher { UserId = user.Id, EmployeeNumber = "T001", HireDate = DateTime.UtcNow };
        context.Teachers.Add(teacher);
        await context.SaveChangesAsync();

        var course1 = new Course { Code = "CS101", Name = "Intro to Programming", Credits = 3, Status = CourseStatus.Active, TeacherId = teacher.Id };
        var archivedCourse = new Course { Code = "CS100", Name = "Old Course", Credits = 3, Status = CourseStatus.Archived, TeacherId = teacher.Id };
        context.Courses.AddRange(course1, archivedCourse);
        await context.SaveChangesAsync();

        var controller = new CoursesController(context);

        // Act
        var result = await controller.GetCourses(includeArchived: true);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var courses = okResult.Value.Should().BeAssignableTo<IEnumerable<CourseResponseDto>>().Subject;
        courses.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateCourse_ReturnsCreatedCourse()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var controller = new CoursesController(context);
        var dto = new CreateCourseDto(
            Code: "CS201",
            Name: "Advanced Programming",
            Description: "Advanced topics in programming",
            Credits: 4,
            TeacherId: null,
            MaxEnrollment: 25
        );

        // Act
        var result = await controller.CreateCourse(dto);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        var course = createdResult.Value.Should().BeOfType<CourseResponseDto>().Subject;
        course.Code.Should().Be("CS201");
        course.Name.Should().Be("Advanced Programming");
        course.Credits.Should().Be(4);
        course.MaxEnrollment.Should().Be(25);
    }

    [Fact]
    public async Task CreateCourse_ReturnsBadRequest_WhenCodeExists()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var existingCourse = new Course { Code = "CS101", Name = "Existing Course", Credits = 3 };
        context.Courses.Add(existingCourse);
        await context.SaveChangesAsync();

        var controller = new CoursesController(context);
        var dto = new CreateCourseDto(
            Code: "CS101",
            Name: "New Course",
            Description: null,
            Credits: 3,
            TeacherId: null,
            MaxEnrollment: 30
        );

        // Act
        var result = await controller.CreateCourse(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task ArchiveCourse_SetsCourseStatusToArchived()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Active };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var controller = new CoursesController(context);

        // Act
        var result = await controller.ArchiveCourse(course.Id);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var archivedCourse = await context.Courses.FindAsync(course.Id);
        archivedCourse!.Status.Should().Be(CourseStatus.Archived);
    }

    [Fact]
    public async Task ActivateCourse_SetsCourseStatusToActive()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Archived };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var controller = new CoursesController(context);

        // Act
        var result = await controller.ActivateCourse(course.Id);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var activatedCourse = await context.Courses.FindAsync(course.Id);
        activatedCourse!.Status.Should().Be(CourseStatus.Active);
    }

    [Fact]
    public async Task AddPrerequisite_AddsPrerequisiteToCourse()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS201", Name = "Advanced Course", Credits = 3 };
        var prereqCourse = new Course { Code = "CS101", Name = "Intro Course", Credits = 3 };
        context.Courses.AddRange(course, prereqCourse);
        await context.SaveChangesAsync();

        var controller = new CoursesController(context);
        var dto = new AddPrerequisiteDto(PrerequisiteCourseId: prereqCourse.Id, MinimumGrade: 60);

        // Act
        var result = await controller.AddPrerequisite(course.Id, dto);

        // Assert
        result.Should().BeOfType<OkResult>();

        var prerequisites = context.CoursePrerequisites.Where(cp => cp.CourseId == course.Id);
        prerequisites.Should().HaveCount(1);
        prerequisites.First().PrerequisiteCourseId.Should().Be(prereqCourse.Id);
    }

    [Fact]
    public async Task AddPrerequisite_ReturnsBadRequest_WhenCourseIsOwnPrerequisite()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var controller = new CoursesController(context);
        var dto = new AddPrerequisiteDto(PrerequisiteCourseId: course.Id, MinimumGrade: null);

        // Act
        var result = await controller.AddPrerequisite(course.Id, dto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }
}
