using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using DevOps_Radegast.Controllers;
using DevOps_Radegast.DTOs;
using DevOps_Radegast.Models;

namespace DevOps_Radegast.Tests.Controllers;

public class GradesControllerTests
{
    private async Task<(Student student, Course course, Assessment assessment)> SetupTestDataAsync(Data.ApplicationDbContext context)
    {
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

        var assessment = new Assessment { CourseId = course.Id, Title = "Quiz 1", Type = AssessmentType.Quiz, MaxScore = 100, Weight = 20 };
        context.Assessments.Add(assessment);
        await context.SaveChangesAsync();

        return (student, course, assessment);
    }

    private async Task<(Student student, Course course, Assessment assessment, Teacher teacher)> SetupTestDataWithTeacherAsync(Data.ApplicationDbContext context)
    {
        var studentUser = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        var teacherUser = new User { Email = "teacher@test.com", PasswordHash = "hash", FirstName = "Prof", LastName = "Smith", Role = UserRole.Teacher };
        context.Users.AddRange(studentUser, teacherUser);
        await context.SaveChangesAsync();

        var student = new Student { UserId = studentUser.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);

        var teacher = new Teacher { UserId = teacherUser.Id, EmployeeNumber = "T001", HireDate = DateTime.UtcNow };
        context.Teachers.Add(teacher);
        await context.SaveChangesAsync();

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3, Status = CourseStatus.Active, TeacherId = teacher.Id };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var enrollment = new Enrollment { StudentId = student.Id, CourseId = course.Id, Status = EnrollmentStatus.Approved };
        context.Enrollments.Add(enrollment);

        var assessment = new Assessment { CourseId = course.Id, Title = "Quiz 1", Type = AssessmentType.Quiz, MaxScore = 100, Weight = 20 };
        context.Assessments.Add(assessment);
        await context.SaveChangesAsync();

        return (student, course, assessment, teacher);
    }

    [Fact]
    public async Task GetGrades_ReturnsAllGrades()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (student, course, assessment, teacher) = await SetupTestDataWithTeacherAsync(context);

        var grade = new Grade { StudentId = student.Id, AssessmentId = assessment.Id, Score = 85, Feedback = "Good work", GradedByTeacherId = teacher.Id };
        context.Grades.Add(grade);
        await context.SaveChangesAsync();

        var controller = new GradesController(context);

        // Act
        var result = await controller.GetGrades();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var grades = okResult.Value.Should().BeAssignableTo<IEnumerable<GradeResponseDto>>().Subject;
        grades.Should().HaveCount(1);
        grades.First().Score.Should().Be(85);
    }

    [Fact]
    public async Task GetGrades_FiltersByStudentId()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (student, course, assessment, teacher) = await SetupTestDataWithTeacherAsync(context);

        var grade = new Grade { StudentId = student.Id, AssessmentId = assessment.Id, Score = 85, GradedByTeacherId = teacher.Id };
        context.Grades.Add(grade);
        await context.SaveChangesAsync();

        var controller = new GradesController(context);

        // Act
        var result = await controller.GetGrades(studentId: student.Id);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var grades = okResult.Value.Should().BeAssignableTo<IEnumerable<GradeResponseDto>>().Subject;
        grades.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateGrade_ReturnsCreatedGrade()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (student, course, assessment) = await SetupTestDataAsync(context);

        var controller = new GradesController(context);
        var dto = new CreateGradeDto(
            StudentId: student.Id,
            AssessmentId: assessment.Id,
            Score: 92,
            Feedback: "Excellent work!",
            GradedByTeacherId: null
        );

        // Act
        var result = await controller.CreateGrade(dto);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        var grade = createdResult.Value.Should().BeOfType<GradeResponseDto>().Subject;
        grade.Score.Should().Be(92);
        grade.Feedback.Should().Be("Excellent work!");
        grade.Percentage.Should().Be(92);
    }

    [Fact]
    public async Task CreateGrade_ReturnsBadRequest_WhenStudentNotEnrolled()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();

        var user = new User { Email = "student@test.com", PasswordHash = "hash", FirstName = "John", LastName = "Doe", Role = UserRole.Student };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var student = new Student { UserId = user.Id, StudentNumber = "S001", EnrollmentDate = DateTime.UtcNow };
        context.Students.Add(student);

        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var assessment = new Assessment { CourseId = course.Id, Title = "Quiz", Type = AssessmentType.Quiz, MaxScore = 100, Weight = 20 };
        context.Assessments.Add(assessment);
        await context.SaveChangesAsync();

        var controller = new GradesController(context);
        var dto = new CreateGradeDto(
            StudentId: student.Id,
            AssessmentId: assessment.Id,
            Score: 85,
            Feedback: null,
            GradedByTeacherId: null
        );

        // Act
        var result = await controller.CreateGrade(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateGrade_ReturnsBadRequest_WhenScoreExceedsMaxScore()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (student, course, assessment) = await SetupTestDataAsync(context);

        var controller = new GradesController(context);
        var dto = new CreateGradeDto(
            StudentId: student.Id,
            AssessmentId: assessment.Id,
            Score: 150,
            Feedback: null,
            GradedByTeacherId: null
        );

        // Act
        var result = await controller.CreateGrade(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UpdateGrade_UpdatesGrade()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (student, course, assessment) = await SetupTestDataAsync(context);

        var grade = new Grade { StudentId = student.Id, AssessmentId = assessment.Id, Score = 70 };
        context.Grades.Add(grade);
        await context.SaveChangesAsync();

        var controller = new GradesController(context);
        var dto = new UpdateGradeDto(Score: 85, Feedback: "Improved after review");

        // Act
        var result = await controller.UpdateGrade(grade.Id, dto);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var updatedGrade = await context.Grades.FindAsync(grade.Id);
        updatedGrade!.Score.Should().Be(85);
        updatedGrade.Feedback.Should().Be("Improved after review");
    }

    [Fact]
    public async Task DeleteGrade_DeletesGrade()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (student, course, assessment) = await SetupTestDataAsync(context);

        var grade = new Grade { StudentId = student.Id, AssessmentId = assessment.Id, Score = 85 };
        context.Grades.Add(grade);
        await context.SaveChangesAsync();

        var controller = new GradesController(context);

        // Act
        var result = await controller.DeleteGrade(grade.Id);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var deletedGrade = await context.Grades.FindAsync(grade.Id);
        deletedGrade.Should().BeNull();
    }
}
