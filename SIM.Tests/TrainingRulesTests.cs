using SIM.Models.Academic;
using SIM.Services;

namespace SIM.Tests;

public sealed class TrainingRulesTests
{
    [Fact]
    public void CompleteMarksRemainInProgressUntilPublished()
    {
        var record = new ClassEnrollment { Midterm = 10m, FinalExam = 10m };
        Assert.Equal("In progress", ClassGrades.Status(record));
    }

    [Theory]
    [InlineData(5, 5, 5, "Passed")]
    [InlineData(1, 7, 4.6, "Failed")]
    [InlineData(7, 6, 6.4, "Passed")]
    public void PublishedResultUsesTheConfiguredWeighting(double midterm, double exam, double overall, string status)
    {
        var record = new ClassEnrollment { Midterm = (decimal)midterm, FinalExam = (decimal)exam,
            PublishedAt = DateTimeOffset.UnixEpoch };
        Assert.Equal((decimal)overall, ClassGrades.Overall(record));
        Assert.Equal(status, ClassGrades.Status(record));
    }

    [Fact]
    public void ReportCardOverallTakesPriorityOverLegacyExamMarks()
    {
        var grade = new ClassEnrollment
        {
            Midterm = 8m, FinalExam = 8m, OverallMark = 4.25m, PublishedAt = DateTimeOffset.UnixEpoch
        };

        Assert.Equal(4.25m, ClassGrades.Overall(grade));
        Assert.Equal("Failed", ClassGrades.Status(grade));
    }

    [Fact]
    public void SundayBelongsToThePreviousMonday()
    {
        Assert.Equal(new DateOnly(2026, 11, 30), AcademicClock.Monday(new DateOnly(2026, 12, 6)));
    }

    [Theory]
    [InlineData(16, 14)]
    [InlineData(17, 21)]
    public void RetakeStartsTwoTeachingWeeksAfterLocalPublication(int utcHour, int earliestDay)
    {
        var published = new DateTimeOffset(2026, 12, 6, utcHour, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateOnly(2026, 12, earliestDay), ClassEnrollmentPolicy.EarliestRetake(published));
    }

    [Fact]
    public void TimetableShowsFailedThroughoutTheClassAfterPublication()
    {
        var enrollment = new ClassEnrollment { OverallMark = 2m };
        Assert.Equal("Attended", WeeklySchedules.StudentStatus(enrollment, true));
        Assert.Equal("Absent", WeeklySchedules.StudentStatus(enrollment, false));
        Assert.Empty(WeeklySchedules.StudentStatus(enrollment, null));

        enrollment.PublishedAt = DateTimeOffset.UnixEpoch;
        Assert.Equal("Failed", WeeklySchedules.StudentStatus(enrollment, true));
        Assert.Equal("Failed", WeeklySchedules.StudentStatus(enrollment, false));
        Assert.Equal("Failed", WeeklySchedules.StudentStatus(enrollment, null));
    }
}
