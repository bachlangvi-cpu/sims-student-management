using System.ComponentModel.DataAnnotations;
using SIM.Models;

namespace SIM.Models.Academic;

public sealed class SectionForm
{
    [Display(Name = "Class code")]
    [Required(ErrorMessage = "Enter a class code."), StringLength(24, ErrorMessage = "{0} must be no more than {1} characters."), RegularExpression(@"[a-zA-Z0-9_-]+", ErrorMessage = "Class code can only contain letters, numbers, hyphens, or underscores.")]
    public string Code { get; set; } = "";
    [Display(Name = "Course")]
    [Required(ErrorMessage = "Select a course.")]
    public string CourseCode { get; set; } = "";
    [Display(Name = "Start date")]
    [Required(ErrorMessage = "Select a start date."), DataType(DataType.Date)]
    public DateOnly? StartsOn { get; set; }
    [Display(Name = "End date")]
    [Required(ErrorMessage = "Select an end date."), DataType(DataType.Date)]
    public DateOnly? EndsOn { get; set; }
    [Range(0, 100, ErrorMessage = "Credits must be between 0 and 100.")]
    public int Credits { get; set; }
    [Range(1, 1000, ErrorMessage = "Class capacity must be between 1 and 1,000.")]
    public int? Capacity { get; set; }
    public bool IsOpen { get; set; } = true;
    [Display(Name = "Assigned instructors")]
    [MinLength(1, ErrorMessage = "Select at least one instructor.")]
    public int[] TeacherIds { get; set; } = [];
}

public sealed class MeetingForm
{
    [Display(Name = "Day"), Range(1, 7, ErrorMessage = "Select a valid day of the week.")] public int Day { get; set; }
    [Display(Name = "Time slot"), Range(1, 8, ErrorMessage = "Select a time slot from 1 to 8.")] public int Slot { get; set; }
    [Display(Name = "Classroom"), Required(ErrorMessage = "Enter a room."), StringLength(40, ErrorMessage = "{0} must be no more than {1} characters.")] public string Room { get; set; } = "";
}

public sealed class GradeForm
{
    [Display(Name = "Student ID"), Required(ErrorMessage = "Select a student."), StringLength(24, ErrorMessage = "{0} must be no more than {1} characters.")] public string StudentCode { get; set; } = "";
    [Display(Name = "Midterm grade"), Range(typeof(decimal), "0", "10", ErrorMessage = "Enter a grade between 0 and 10.")] public decimal? Midterm { get; set; }
    [Display(Name = "Final exam grade"), Range(typeof(decimal), "0", "10", ErrorMessage = "Enter a grade between 0 and 10.")] public decimal? FinalExam { get; set; }
    public bool Publish { get; set; }
}

public sealed record SectionSummary(int Id, string Code, string CourseName, string CourseCode, DateOnly StartsOn, DateOnly EndsOn,
    bool IsOpen, int RosterSize, DateTimeOffset? ArchivedAt = null);
public sealed record SectionEditor(SectionForm Form, int? Id, IReadOnlyList<Course> Courses,
    IReadOnlyList<AccountOption> Teachers);
public sealed record GradeRow(string StudentCode, string FullName, decimal? Midterm, decimal? FinalExam,
    decimal? Overall, string Status);
public sealed record SectionDetails(SectionSummary Section, string Program, IReadOnlyList<string> TeacherNames,
    IReadOnlyList<ClassMeeting> Meetings, IReadOnlyList<GradeRow> Roster, IReadOnlyList<StudentProfile> Candidates);
public sealed record EnrollmentStudentOption(string Code, string FullName);
public sealed record ClassEnrollmentOptions(IReadOnlyList<EnrollmentStudentOption> Students, string? Message);
public sealed record ScheduleItem(DateOnly Date, int Slot, int SectionId, string SectionCode, string CourseName,
    string Room, string Status, int RosterSize = 0);
public sealed record WeekSchedule(DateOnly Monday, IReadOnlyList<ScheduleItem> Items, DateOnly FocusDate);
public sealed record StudentResult(string CourseCode, string CourseName, string SectionCode,
    decimal? Midterm, decimal? Overall, string Status, IReadOnlyList<SectionSummary> RetryClasses, int SectionId = 0,
    int? Attendance = null, bool NeedsRetake = false, DateOnly? RetakeFrom = null, DateOnly? StudyFrom = null);
public sealed record RequestRow(int Id, string StudentName, string SectionCode, string CourseName, string Status,
    DateTimeOffset SubmittedAt, DateTimeOffset? DecidedAt, string? Reason, string? RegistrationReason = null,
    bool IsRetake = true, string StudentCode = "", DateOnly? StudyFrom = null, bool IsArchived = false);
public sealed record StudentLearning(IReadOnlyList<StudentResult> Results, IReadOnlyList<RequestRow> Requests);
