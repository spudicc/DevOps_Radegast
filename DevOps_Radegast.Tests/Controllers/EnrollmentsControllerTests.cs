using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using DevOps_Radegast.Controllers;
using DevOps_Radegast.DTOs;
using DevOps_Radegast.Models;

namespace DevOps_Radegast.Tests.Controllers;

public class EnrollmentsControllerTests
{
    [Fact]
    public async Task GetEnrollments_ReturnsAllEnrollments()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Active };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var enrollment = new Enrollment { StudentId = student.Id, CourseId = course.Id, Status = EnrollmentStatus.Approved };
        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();

        var controller = new EnrollmentsController(context);

        // Act
        var result = await controller.GetEnrollments();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var enrollments = okResult.Value.Should().BeAssignableTo<IEnumerable<EnrollmentResponseDto>>().Subject;
        enrollments.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateEnrollment_ReturnsCreatedEnrollment()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Active, MaxEnrollment = 30 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var controller = new EnrollmentsController(context);
        var dto = new CreateEnrollmentDto(StudentId: student.Id, CourseId: course.Id, Notes: "Test enrollment");

        // Act
        var result = await controller.CreateEnrollment(dto);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        var enrollment = createdResult.Value.Should().BeOfType<EnrollmentResponseDto>().Subject;
        enrollment.StudentId.Should().Be(student.Id);
        enrollment.CourseId.Should().Be(course.Id);
        enrollment.Status.Should().Be(EnrollmentStatus.Pending);
    }

    [Fact]
    public async Task CreateEnrollment_ReturnsBadRequest_WhenCourseIsInactive()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Archived };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var controller = new EnrollmentsController(context);
        var dto = new CreateEnrollmentDto(StudentId: student.Id, CourseId: course.Id, Notes: null);

        // Act
        var result = await controller.CreateEnrollment(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateEnrollment_ReturnsBadRequest_WhenCourseIsFull()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        var user1 = new User { Email = "student1@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        var user2 = new User { Email = "student2@test.com", PasswordHash = "hash", FirstName = "Jane", LastName = "Doe", Role = UserRole.Student };
        context.Users.AddRange(user1, user2);
        await context.SaveChangesAsync();

        var student1 = new Student { UserId = user1.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        var student2 = new Student { UserId = user2.Id, StudentNumber = "S002", EnrollmentDate = DateTime.UtcNow };
        context.Students.AddRange(student1, student2);

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Active, MaxEnrollment = 1 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var existingEnrollment = new Enrollment { StudentId = student1.Id, CourseId = course.Id, Status = EnrollmentStatus.Approved };
        context.Enrollments.Add(existingEnrollment);
        await context.SaveChangesAsync();

        var controller = new EnrollmentsController(context);
        var dto = new CreateEnrollmentDto(StudentId: student2.Id, CourseId: course.Id, Notes: null);

        // Act
        var result = await controller.CreateEnrollment(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UpdateEnrollmentStatus_UpdatesStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Active, MaxEnrollment = 30 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var enrollment = new Enrollment { StudentId = student.Id, CourseId = course.Id, Status = EnrollmentStatus.Pending };
        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();

        var controller = new EnrollmentsController(context);
        var dto = new UpdateEnrollmentStatusDto(Status: EnrollmentStatus.Approved, Notes: "Approved by admin");

        // Act
        var result = await controller.UpdateEnrollmentStatus(enrollment.Id, dto);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var updatedEnrollment = await context.Enrollments.FindAsync(enrollment.Id);
        updatedEnrollment!.Status.Should().Be(EnrollmentStatus.Approved);
    }

    [Fact]
    public async Task WithdrawEnrollment_SetsStatusToWithdrawn()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Active };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var enrollment = new Enrollment { StudentId = student.Id, CourseId = course.Id, Status = EnrollmentStatus.Approved };
        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();

        var controller = new EnrollmentsController(context);

        // Act
        var result = await controller.WithdrawEnrollment(enrollment.Id);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var withdrawnEnrollment = await context.Enrollments.FindAsync(enrollment.Id);
        withdrawnEnrollment!.Status.Should().Be(EnrollmentStatus.Withdrawn);
    }
}
