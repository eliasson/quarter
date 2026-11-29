using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Quarter.Core.Models;
using Quarter.Core.Repositories;
using Quarter.Core.UnitTest.TestUtils;
using Quarter.Core.Utils;

namespace Quarter.Core.UnitTest.Repositories;

public abstract class GlobalTimesheetRepositoryTest
{
    protected abstract IRepositoryFactory Factory { get; }

    private readonly IdOf<Project> _projectId = IdOf<Project>.Random();
    private readonly IdOf<Activity> _activityId = IdOf<Activity>.Random();

    [SetUp]
    public async Task Setup()
    {
        // This will truncate the entire table, i.e. all users' data.
        await Factory.TimesheetRepository(IdOf<User>.Random()).Truncate(CancellationToken.None);
    }

    [Test]
    public async Task ShouldBeEmptyWhenNoTimeIsRegistered()
    {
        var totals = await Factory.GlobalTimesheetRepository().GetTotalMinutesPerUserAsync(CancellationToken.None);

        Assert.That(totals, Is.Empty);
    }

    [Test]
    public async Task ShouldNotIncludeUserWithOnlyEmptyTimesheets()
    {
        var userId = IdOf<User>.Random();
        await StoreTimesheetAsync(userId, Timesheet.CreateForDate(Date.Random()));

        var totals = await Factory.GlobalTimesheetRepository().GetTotalMinutesPerUserAsync(CancellationToken.None);

        Assert.That(totals, Is.Empty);
    }

    [Test]
    public async Task ShouldReturnTotalMinutesPerUser()
    {
        var userOne = IdOf<User>.Random();
        var userTwo = IdOf<User>.Random();
        var date = Date.Random();

        await StoreTimesheetAsync(userOne, TimesheetWithSlots(date, (0, 2), (8, 4)));
        await StoreTimesheetAsync(userOne, TimesheetWithSlots(new Date(date.DateTime.AddDays(1)), (0, 3)));
        await StoreTimesheetAsync(userTwo, TimesheetWithSlots(date, (12, 1)));

        var totals = await Factory.GlobalTimesheetRepository().GetTotalMinutesPerUserAsync(CancellationToken.None);

        Assert.That(totals, Is.EquivalentTo(new Dictionary<IdOf<User>, int>
        {
            [userOne] = (2 + 4 + 3) * 15,
            [userTwo] = 1 * 15,
        }));
    }

    private Timesheet TimesheetWithSlots(Date date, params (int Offset, int Duration)[] slots)
    {
        var timesheet = Timesheet.CreateForDate(date);
        foreach (var (offset, duration) in slots)
            timesheet.Register(new ActivityTimeSlot(_projectId, _activityId, offset, duration));
        return timesheet;
    }

    private Task<Timesheet> StoreTimesheetAsync(IdOf<User> userId, Timesheet timesheet)
        => Factory.TimesheetRepository(userId).CreateAsync(timesheet, CancellationToken.None);
}

[TestFixture]
public class InMemoryGlobalTimesheetRepositoryTest : GlobalTimesheetRepositoryTest
{
    protected override IRepositoryFactory Factory { get; } = new InMemoryRepositoryFactory();
}

[TestFixture]
[Category(TestCategories.DatabaseDependency)]
public class PostgresGlobalTimesheetRepositoryTest : GlobalTimesheetRepositoryTest
{
    protected override IRepositoryFactory Factory { get; } = new PostgresRepositoryFactory(UnitTestPostgresConnectionProvider.Instance);
}
