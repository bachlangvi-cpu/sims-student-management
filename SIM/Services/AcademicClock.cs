namespace SIM.Services;

public sealed class AcademicClock(TimeProvider clock)
{
    public DateTimeOffset Now => clock.GetUtcNow();

    // Teaching weeks are shown in Vietnam time and begin on Monday.
    public DateOnly Today => LocalDate(Now);
    public static DateOnly LocalDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(instant.ToOffset(TimeSpan.FromHours(7)).Date);
    public static DateOnly Monday(DateOnly date) => date.AddDays(-((int)date.DayOfWeek + 6) % 7);
}
