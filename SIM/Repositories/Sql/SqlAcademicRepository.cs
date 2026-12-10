using System.Data;
using Microsoft.EntityFrameworkCore;
using SIM.Interfaces;
using SIM.Models.Academic;
using SIM.SimsDB;

namespace SIM.Repositories.Sql;

public sealed class SqlAcademicRepository(SimsDbContext db) : IAcademicRepository
{
    public AcademicData Read() => new(
        db.Students.AsNoTracking().ToList(), db.Courses.AsNoTracking().ToList(),
        db.Enrollments.AsNoTracking().ToList());

    public string? Update(Func<AcademicData, (AcademicData Data, string? Error)> operation)
    {
        using var transaction = db.Database.CurrentTransaction is null
            ? db.Database.BeginTransaction(IsolationLevel.Serializable) : null;

        var current = Read();
        var (updated, error) = operation(current);
        if (error is not null)
            return error;

        if (updated.Courses != current.Courses)
        {
            var oldPrograms = current.Courses.ToDictionary(c => c.Code, c => c.Program);
            var changedPrograms = updated.Courses.Where(c => oldPrograms.TryGetValue(c.Code, out var program) &&
                !string.Equals(program, c.Program, StringComparison.OrdinalIgnoreCase)).Select(c => c.Code).ToArray();
            if (changedPrograms.Length > 0 && db.ClassEnrollments.Any(e =>
                db.ClassSections.Any(s => s.Id == e.SectionId && changedPrograms.Contains(s.CourseCode))))
                return "The program cannot be changed because the course has class enrollment records.";
        }

        ApplyChanges(db.Students, current.Students, updated.Students, s => s.Code);
        ApplyChanges(db.Courses, current.Courses, updated.Courses, c => c.Code);
        ApplyChanges(db.Enrollments, current.Enrollments, updated.Enrollments,
            e => (e.StudentCode, e.CourseCode));
        db.SaveChanges();
        transaction?.Commit();
        return null;
    }

    private static void ApplyChanges<T, TKey>(DbSet<T> table, IReadOnlyList<T> current,
        IReadOnlyList<T> updated, Func<T, TKey> key) where T : class where TKey : notnull
    {
        if (ReferenceEquals(current, updated))
            return;

        var existing = current.ToDictionary(key);
        foreach (var row in updated)
        {
            if (!existing.Remove(key(row), out var old))
                table.Add(row);
            else if (!Equals(old, row))
                table.Update(row);
        }

        table.RemoveRange(existing.Values);
    }
}
