using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SIM.SimsDB;

namespace SIM.Repositories.Sql;

internal static class TrainingTransactions
{
    // A caller can group multiple writes in one transaction. Each standalone write owns its transaction.
    public static IDbContextTransaction? BeginWrite(SimsDbContext db) =>
        db.Database.CurrentTransaction is null ? db.Database.BeginTransaction(IsolationLevel.Serializable) : null;
}
