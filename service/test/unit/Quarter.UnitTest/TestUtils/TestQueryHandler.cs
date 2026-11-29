using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Quarter.Core.Models;
using Quarter.Core.Queries;
using Quarter.Core.Repositories;
using Quarter.Core.Utils;

namespace Quarter.UnitTest.TestUtils;

public class TestQueryHandler : IQueryHandler
{
    public TimesheetSummaryQueryResult FakeTimesheetSummaryQueryResult { get; set; }
    public WeeklyReportResult FakeWeeklyReportResult { get; set; }
    public UsageOverTime FakeMonthlyReportResult { get; set; }
    public ReadOnlyDictionary<IdOf<User>, int> FakeTotalMinutesPerUserResult { get; set; } = new Dictionary<IdOf<User>, int>().AsReadOnly();

    public Task<TimesheetSummaryQueryResult> ExecuteAsync(TimesheetSummaryQuery query, OperationContext oc, CancellationToken ct)
        => Task.FromResult(FakeTimesheetSummaryQueryResult);

    public Task<WeeklyReportResult> ExecuteAsync(WeeklyReportQuery query, OperationContext oc, CancellationToken ct)
        => Task.FromResult(FakeWeeklyReportResult);

    public Task<UsageOverTime> ExecuteAsync(MonthlyReportQuery query, OperationContext oc, CancellationToken ct)
        => Task.FromResult(FakeMonthlyReportResult);

    public Task<ReadOnlyDictionary<IdOf<User>, int>> ExecuteAsync(TotalMinutesPerUserQuery query, OperationContext oc, CancellationToken ct)
        => Task.FromResult(FakeTotalMinutesPerUserResult);
}
