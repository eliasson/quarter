using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Quarter.Core.Models;
using Quarter.Core.Queries;
using Quarter.Core.Utils;

namespace Quarter.Core.UnitTest.Queries;

[TestFixture]
public class TotalMinutesPerUserQueryTest
{
    public class WhenNoTimeIsRegistered : QueryTestBase
    {
        private ReadOnlyDictionary<IdOf<User>, int> _result;

        [OneTimeSetUp]
        public async Task Setup()
            => _result = await QueryHandler.ExecuteAsync(new TotalMinutesPerUserQuery(), OperationContext(), CancellationToken.None);

        [Test]
        public void ItShouldBeEmpty()
            => Assert.That(_result, Is.Empty);
    }

    public class WhenTimeIsRegisteredForSeveralUsers : QueryTestBase
    {
        private readonly IdOf<User> _otherUser = IdOf<User>.Random();
        private ReadOnlyDictionary<IdOf<User>, int> _result;

        [OneTimeSetUp]
        public async Task Setup()
        {
            var projectId = IdOf<Project>.Random();
            var activityId = IdOf<Activity>.Random();

            var actingUserTimesheet = Timesheet.CreateForDate(Date.Today());
            actingUserTimesheet.Register(new ActivityTimeSlot(projectId, activityId, 0, 4));
            await StoreTimesheet(ActingUser, actingUserTimesheet);

            var otherUserTimesheet = Timesheet.CreateForDate(Date.Today());
            otherUserTimesheet.Register(new ActivityTimeSlot(projectId, activityId, 8, 2));
            await StoreTimesheet(_otherUser, otherUserTimesheet);

            _result = await QueryHandler.ExecuteAsync(new TotalMinutesPerUserQuery(), OperationContext(), CancellationToken.None);
        }

        [Test]
        public void ItShouldContainTotalMinutesForAllUsers()
            => Assert.That(_result, Is.EquivalentTo(new Dictionary<IdOf<User>, int>
            {
                [ActingUser] = 4 * 15,
                [_otherUser] = 2 * 15,
            }));
    }
}
