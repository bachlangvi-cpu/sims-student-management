using SIM.Models.Academic;

namespace SIM.Interfaces;

public interface IAcademicRepository
{
    AcademicData Read();
    string? Update(Func<AcademicData, (AcademicData Data, string? Error)> operation);
}
