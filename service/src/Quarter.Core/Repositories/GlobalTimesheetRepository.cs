using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Quarter.Core.Models;

namespace Quarter.Core.Repositories;

/// <summary>
/// Read-only repository for querying timesheets statistics across all users.
///
/// This is only intended to be used for reporting, etc. It skips the user/tenant isolation.
/// </summary>
public interface IGlobalTimesheetRepository
{
    /// <summary>
    /// Get the total number of registered minutes per user. Users without any registered time are not included.
    /// </summary>
    /// <param name="ct">Token used to cancel the operation.</param>
    Task<ReadOnlyDictionary<IdOf<User>, int>> GetTotalMinutesPerUserAsync(CancellationToken ct);
}

public class InMemoryGlobalTimesheetRepository(IReadOnlyDictionary<IdOf<User>, ITimesheetRepository> timesheetRepositories)
    : IGlobalTimesheetRepository
{
    public async Task<ReadOnlyDictionary<IdOf<User>, int>> GetTotalMinutesPerUserAsync(CancellationToken ct)
    {
        var result = new Dictionary<IdOf<User>, int>();

        foreach (var (userId, repository) in timesheetRepositories)
        {
            var total = await repository.GetAllAsync(ct).Select(ts => ts.TotalMinutes()).SumAsync(ct);
            if (total > 0)
                result[userId] = total;
        }

        return result.AsReadOnly();
    }
}

public class PostgresGlobalTimesheetRepository(IPostgresConnectionProvider connectionProvider) : IGlobalTimesheetRepository
{
    private const string SlotTableName = "timeslot";
    private const string UserIdColumnName = "userid";

    public async Task<ReadOnlyDictionary<IdOf<User>, int>> GetTotalMinutesPerUserAsync(CancellationToken ct)
    {
        await using var connection = await connectionProvider.GetConnectionAsync(ct);
        await using var command = connection.CreateCommand();

        command.CommandText =
            $"SELECT {UserIdColumnName}, SUM(duration) FROM {SlotTableName} " +
            $"WHERE {UserIdColumnName} IS NOT NULL GROUP BY {UserIdColumnName}";

        var result = new Dictionary<IdOf<User>, int>();

        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var userId = IdOf<User>.Of(reader.GetGuid(0));
            var totalSlots = Convert.ToInt32(reader.GetInt64(1)); // SUM(smallint) is bigint
            if (totalSlots > 0)
                result[userId] = totalSlots * 15;
        }

        return result.AsReadOnly();
    }
}
