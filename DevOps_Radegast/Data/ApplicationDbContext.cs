using Microsoft.EntityFrameworkCore;
using DevOps_Radegast.Models;

namespace DevOps_Radegast.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Schedule> Schedules => Set<Schedule>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasIndex(s => s.StudentNumber).IsUnique();
            entity.HasOne(s => s.User)
                  .WithMany()
                  .HasForeignKey(s => s.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Teacher>(entity =>
        {
            entity.HasIndex(t => t.EmployeeNumber).IsUnique();
            entity.HasOne(t => t.User)
                  .WithMany()
                  .HasForeignKey(t => t.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasIndex(c => c.Code).IsUnique();
            entity.HasOne(c => c.Teacher)
                  .WithMany(t => t.Courses)
                  .HasForeignKey(c => c.TeacherId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.HasIndex(e => new { e.StudentId, e.CourseId }).IsUnique();
            entity.HasOne(e => e.Student)
                  .WithMany(s => s.Enrollments)
                  .HasForeignKey(e => e.StudentId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Course)
                  .WithMany(c => c.Enrollments)
                  .HasForeignKey(e => e.CourseId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Schedule>(entity =>
        {
            entity.HasOne(s => s.Course)
                  .WithMany(c => c.Schedules)
                  .HasForeignKey(s => s.CourseId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Assessment>(entity =>
        {
            entity.HasOne(a => a.Course)
                  .WithMany(c => c.Assessments)
                  .HasForeignKey(a => a.CourseId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.Property(a => a.MaxScore).HasPrecision(10, 2);
            entity.Property(a => a.Weight).HasPrecision(5, 2);
        });

        modelBuilder.Entity<Grade>(entity =>
        {
            entity.HasIndex(g => new { g.StudentId, g.AssessmentId }).IsUnique();
            entity.HasOne(g => g.Student)
                  .WithMany(s => s.Grades)
                  .HasForeignKey(g => g.StudentId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(g => g.Assessment)
                  .WithMany(a => a.Grades)
                  .HasForeignKey(g => g.AssessmentId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(g => g.GradedByTeacher)
                  .WithMany()
                  .HasForeignKey(g => g.GradedByTeacherId)
                  .OnDelete(DeleteBehavior.SetNull);
            entity.Property(g => g.Score).HasPrecision(10, 2);
        });

        modelBuilder.Entity<CoursePrerequisite>(entity =>
        {
            entity.HasIndex(cp => new { cp.CourseId, cp.PrerequisiteCourseId }).IsUnique();
            entity.HasOne(cp => cp.Course)
                  .WithMany(c => c.Prerequisites)
                  .HasForeignKey(cp => cp.CourseId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(cp => cp.PrerequisiteCourse)
                  .WithMany()
                  .HasForeignKey(cp => cp.PrerequisiteCourseId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.Property(cp => cp.MinimumGrade).HasPrecision(5, 2);
        });
    }
}
