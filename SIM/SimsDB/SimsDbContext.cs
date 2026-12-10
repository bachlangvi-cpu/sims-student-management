using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.SimsDB.Entities;

namespace SIM.SimsDB;

public class SimsDbContext(DbContextOptions<SimsDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<StudentProfile> Students => Set<StudentProfile>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    public DbSet<ClassSection> ClassSections => Set<ClassSection>();
    public DbSet<ClassTeacher> ClassTeachers => Set<ClassTeacher>();
    public DbSet<ClassMeeting> ClassMeetings => Set<ClassMeeting>();
    public DbSet<ClassEnrollment> ClassEnrollments => Set<ClassEnrollment>();
    public DbSet<ClassRequest> ClassRequests => Set<ClassRequest>();
    public DbSet<ClassAttendance> ClassAttendance => Set<ClassAttendance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        TrainingModel.Configure(modelBuilder);
        var user = modelBuilder.Entity<User>();
        user.ToTable("Users");
        user.HasKey(u => u.Id);
        user.HasIndex(u => u.Uername).IsUnique();
        user.HasIndex(u => u.Email).IsUnique();
        user.Property(u => u.Role).HasDefaultValue("student");
        user.Property(u => u.Status).HasDefaultValue((byte)0);

        var student = modelBuilder.Entity<StudentProfile>();
        student.ToTable("SimStudents");
        student.HasKey(s => s.Code);
        student.HasOne<User>().WithOne().HasForeignKey<StudentProfile>(s => s.UserId).OnDelete(DeleteBehavior.Restrict);

        var course = modelBuilder.Entity<Course>();
        course.ToTable("SimCourses");
        course.HasKey(c => c.Code);
        course.HasOne<User>().WithMany().HasForeignKey(c => c.TeacherId).OnDelete(DeleteBehavior.Restrict);

        var enrollment = modelBuilder.Entity<Enrollment>();
        enrollment.ToTable("SimEnrollments");
        enrollment.HasKey(e => new { e.StudentCode, e.CourseCode });
        enrollment.HasOne<StudentProfile>().WithMany().HasForeignKey(e => e.StudentCode).OnDelete(DeleteBehavior.Restrict);
        enrollment.HasOne<Course>().WithMany().HasForeignKey(e => e.CourseCode).OnDelete(DeleteBehavior.Restrict);
    }
}
