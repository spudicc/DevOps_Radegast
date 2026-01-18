using Xunit;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using DevOps_Radegast.Controllers;
using DevOps_Radegast.DTOs;
using DevOps_Radegast.Models;

namespace DevOps_Radegast.Tests.Controllers;

public class AssessmentsControllerTests
{
    [Fact]
    public async Task GetAssessments_ReturnsAllAssessments()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var assessment = new Assessment
        {
            CourseId = course.Id,
            Title = "Midterm Exam",
            Type = AssessmentType.Exam,
            MaxScore = 100,
            Weight = 30
        };
        context.Assessments.Add(assessment);
        await context.SaveChangesAsync();

        var controller = new AssessmentsController(context);

        // Act
        var result = await controller.GetAssessments();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var assessments = okResult.Value.Should().BeAssignableTo<IEnumerable<AssessmentResponseDto>>().Subject;
        assessments.Should().HaveCount(1);
        assessments.First().Title.Should().Be("Midterm Exam");
    }

    [Fact]
    public async Task GetAssessments_FiltersByCourseId()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course1 = new Course { Code = "CS101", Name = "Course 1", Credits = 3 };
        var course2 = new Course { Code = "CS102", Name = "Course 2", Credits = 3 };
        context.Courses.AddRange(course1, course2);
        await context.SaveChangesAsync();

        var assessment1 = new Assessment { CourseId = course1.Id, Title = "Quiz 1", Type = AssessmentType.Quiz, MaxScore = 50, Weight = 10 };
        var assessment2 = new Assessment { CourseId = course2.Id, Title = "Quiz 2", Type = AssessmentType.Quiz, MaxScore = 50, Weight = 10 };
        context.Assessments.AddRange(assessment1, assessment2);
        await context.SaveChangesAsync();

        var controller = new AssessmentsController(context);

        // Act
        var result = await controller.GetAssessments(courseId: course1.Id);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var assessments = okResult.Value.Should().BeAssignableTo<IEnumerable<AssessmentResponseDto>>().Subject;
        assessments.Should().HaveCount(1);
        assessments.First().Title.Should().Be("Quiz 1");
    }

    [Fact]
    public async Task CreateAssessment_ReturnsCreatedAssessment()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var controller = new AssessmentsController(context);
        var dto = new CreateAssessmentDto(
            CourseId: course.Id,
            Title: "Final Project",
            Description: "Build a complete application",
            Type: AssessmentType.Project,
            MaxScore: 100,
            Weight: 40,
            DueDate: DateTime.UtcNow.AddDays(30)
        );

        // Act
        var result = await controller.CreateAssessment(dto);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        var assessment = createdResult.Value.Should().BeOfType<AssessmentResponseDto>().Subject;
        assessment.Title.Should().Be("Final Project");
        assessment.Type.Should().Be(AssessmentType.Project);
        assessment.MaxScore.Should().Be(100);
        assessment.Weight.Should().Be(40);
    }

    [Fact]
    public async Task CreateAssessment_ReturnsBadRequest_WhenWeightExceeds100()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var existingAssessment = new Assessment
        {
            CourseId = course.Id,
            Title = "Midterm",
            Type = AssessmentType.Exam,
            MaxScore = 100,
            Weight = 80
        };
        context.Assessments.Add(existingAssessment);
        await context.SaveChangesAsync();

        var controller = new AssessmentsController(context);
        var dto = new CreateAssessmentDto(
            CourseId: course.Id,
            Title: "Final",
            Description: null,
            Type: AssessmentType.Exam,
            MaxScore: 100,
            Weight: 30,
            DueDate: null
        );

        // Act
        var result = await controller.CreateAssessment(dto);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UpdateAssessment_UpdatesAssessment()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var assessment = new Assessment
        {
            CourseId = course.Id,
            Title = "Quiz",
            Type = AssessmentType.Quiz,
            MaxScore = 50,
            Weight = 10
        };
        context.Assessments.Add(assessment);
        await context.SaveChangesAsync();

        var controller = new AssessmentsController(context);
        var dto = new UpdateAssessmentDto(
            Title: "Updated Quiz",
            Description: "Updated description",
            Type: null,
            MaxScore: 100,
            Weight: null,
            DueDate: null
        );

        // Act
        var result = await controller.UpdateAssessment(assessment.Id, dto);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var updatedAssessment = await context.Assessments.FindAsync(assessment.Id);
        updatedAssessment!.Title.Should().Be("Updated Quiz");
        updatedAssessment.MaxScore.Should().Be(100);
    }

    [Fact]
    public async Task DeleteAssessment_DeletesAssessment_WhenNoGradesExist()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var course = new Course { Code = "CS101", Name = "Test Course", Credits = 3 };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var assessment = new Assessment
        {
            CourseId = course.Id,
            Title = "Quiz",
            Type = AssessmentType.Quiz,
            MaxScore = 50,
            Weight = 10
        };
        context.Assessments.Add(assessment);
        await context.SaveChangesAsync();

        var controller = new AssessmentsController(context);

        // Act
        var result = await controller.DeleteAssessment(assessment.Id);

        // Assert
        result.Should().BeOfType<NoContentResult>();

        var deletedAssessment = await context.Assessments.FindAsync(assessment.Id);
        deletedAssessment.Should().BeNull();
    }
}
