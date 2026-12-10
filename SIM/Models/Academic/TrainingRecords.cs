namespace SIM.Models.Academic;

public sealed class ClassSection
{
    public int Id { get; set; }
    public int Credits { get; set; }
    public int? Capacity { get; set; }
    public string Code { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public bool IsOpen { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
}

public sealed record ClassTeacher(int SectionId, int TeacherId);

public sealed record ClassMeeting(int SectionId, int Day, int Slot, string Room);

public sealed class ClassEnrollment
{
    public int SectionId { get; set; }
    public string StudentCode { get; set; } = "";
    public int? AttendancePercent { get; set; }
    public decimal? OverallMark { get; set; }
    public decimal? Midterm { get; set; }
    public decimal? FinalExam { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateOnly? StudyFrom { get; set; }
}

public sealed class ClassRequest
{
    public int Id { get; set; }
    public int SectionId { get; set; }
    public string StudentCode { get; set; } = "";
    public string Status { get; set; } = RequestStatus.Pending;
    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? Reason { get; set; }
    public string? RegistrationReason { get; set; }
    public bool IsRetake { get; set; } = true;
}

public static class RequestStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class StudentLifecycle
{
    public const string Active = "Active";
    public const string OnLeave = "On leave";
    public const string Withdrawn = "Withdrawn";
    public const string Deleted = "Deleted";
}
