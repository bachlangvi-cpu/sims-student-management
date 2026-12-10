using Microsoft.EntityFrameworkCore;
using SIM.Models.Academic;
using SIM.SimsDB.Entities;

namespace SIM.SimsDB;

internal static class TrainingModel
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<StudentProfile>().Property(s => s.Lifecycle).HasMaxLength(16);

        var section = model.Entity<ClassSection>();
        section.ToTable("SimClassSections", "dbo");
        section.HasKey(s => s.Id);
        section.Property(s => s.Code).HasMaxLength(24);
        section.Property(s => s.CourseCode).HasMaxLength(24);
        section.HasOne<Course>().WithMany().HasForeignKey(s => s.CourseCode).OnDelete(DeleteBehavior.Restrict);

        var teacher = model.Entity<ClassTeacher>();
        teacher.ToTable("SimClassTeachers", "dbo");
        teacher.HasKey(t => new { t.SectionId, t.TeacherId });
        teacher.HasOne<ClassSection>().WithMany().HasForeignKey(t => t.SectionId);
        teacher.HasOne<User>().WithMany().HasForeignKey(t => t.TeacherId).OnDelete(DeleteBehavior.Restrict);

        var meeting = model.Entity<ClassMeeting>();
        meeting.ToTable("SimClassMeetings", "dbo");
        meeting.HasKey(m => new { m.SectionId, m.Day, m.Slot });
        meeting.Property(m => m.Room).HasMaxLength(40);
        meeting.HasOne<ClassSection>().WithMany().HasForeignKey(m => m.SectionId);

        var enrollment = model.Entity<ClassEnrollment>();
        enrollment.ToTable("SimClassEnrollments", "dbo");
        enrollment.HasKey(e => new { e.SectionId, e.StudentCode });
        enrollment.Property(e => e.StudentCode).HasMaxLength(24);
        enrollment.Property(e => e.Midterm).HasPrecision(4, 2);
        enrollment.Property(e => e.FinalExam).HasPrecision(4, 2);
        enrollment.Property(e => e.OverallMark).HasPrecision(4, 2);

        var attendance = model.Entity<ClassAttendance>();
        attendance.ToTable("SimClassAttendance", "dbo");
        attendance.HasKey(a => new { a.SectionId, a.StudentCode, a.MeetingDate, a.Slot });
        attendance.Property(a => a.StudentCode).HasMaxLength(24);
        attendance.HasOne<ClassEnrollment>().WithMany()
            .HasForeignKey(a => new { a.SectionId, a.StudentCode });
        enrollment.HasOne<ClassSection>().WithMany().HasForeignKey(e => e.SectionId);
        enrollment.HasOne<StudentProfile>().WithMany().HasForeignKey(e => e.StudentCode).OnDelete(DeleteBehavior.Restrict);

        var request = model.Entity<ClassRequest>();
        request.ToTable("SimClassRequests", "dbo");
        request.HasKey(r => r.Id);
        request.Property(r => r.StudentCode).HasMaxLength(24);
        request.Property(r => r.Status).HasMaxLength(12);
        request.Property(r => r.Reason).HasMaxLength(400);
        request.Property(r => r.RegistrationReason).HasMaxLength(400);
        request.HasOne<ClassSection>().WithMany().HasForeignKey(r => r.SectionId);
        request.HasOne<StudentProfile>().WithMany().HasForeignKey(r => r.StudentCode).OnDelete(DeleteBehavior.Restrict);
    }
}
