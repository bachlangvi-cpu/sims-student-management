using System.ComponentModel.DataAnnotations;

namespace SIM.Models.Academic;

public sealed record PortalNotice(string Title, string Message);
public sealed record PortalIdentity(string Name, string Email, string Initials, IReadOnlyList<PortalNotice> Notices);
public sealed record TrainingOverview(int StudentCount, int OpenCount, int TeacherCount, int PendingCount,
    IReadOnlyList<ClassCard> Classes);
public sealed record ClassCard(SectionSummary Section, int Credits, int? Capacity, string Teachers,
    IReadOnlyList<ClassMeeting> Meetings);
public sealed record TrainingDirectory(IReadOnlyList<ClassCard> Classes, IReadOnlyList<RequestRow> Requests, int PendingCount);
public sealed record RegistrationOption(ClassCard Class, bool IsRetake, string? Status, string? Unavailable);
public sealed record RegistrationPage(IReadOnlyList<RegistrationOption> Classes, IReadOnlyList<RequestRow> Requests,
    IReadOnlyList<string> FailedCourses, bool HasProfile);
public sealed record ReportCardRow(int SectionId, string SectionCode, GradeRow Grade, int? Attendance, decimal? OverallMark,
    DateTimeOffset? PublishedAt);
public sealed record ReportCard(string? SectionCode, IReadOnlyList<ReportCardRow> Rows, bool IsHistory);
public sealed record AttendanceSlot(int Slot, string Room);
public sealed record AttendanceOptions(IReadOnlyList<AttendanceSlot> Slots, string? Message = null);
public sealed record ClassAttendance(int SectionId, string StudentCode, DateOnly MeetingDate, int Slot, bool Present);

public sealed class PersonalContactForm
{
    [Display(Name = "Contact phone number"), StringLength(20, ErrorMessage = "Phone number must be no more than 20 characters.")]
    public string? Phone { get; set; }
    [Display(Name = "Current address"), StringLength(50, ErrorMessage = "Address must be no more than 50 characters.")]
    public string? Address { get; set; }
}

public sealed record PersonalContact(string Username, string Email, string Role, PersonalContactForm Form);
