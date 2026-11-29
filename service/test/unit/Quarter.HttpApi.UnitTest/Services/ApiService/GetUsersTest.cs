using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Quarter.Core.Models;
using Quarter.Core.Utils;

namespace Quarter.HttpApi.UnitTest.Services;

[TestFixture]
public class GetUsersTest
{
    [TestFixture]
    public class WhenUserIsAdmin : TestCase
    {
        private readonly OperationContext _oc = CreateOperationContext();

        [OneTimeSetUp]
        public async Task Setup()
        {
            var jane = await AddUser("jane.doe@example.com", u => u.AssignRole(UserRole.Administrator));
            await AddUser("john.doe@example.com", u => u.AssignRole(UserRole.Administrator));

            var timesheet = Timesheet.CreateForDate(Date.Today());
            timesheet.Register(new ActivityTimeSlot(IdOf<Project>.Random(), IdOf<Activity>.Random(), 0, 3));
            await AddTimesheetAsync(jane.Id, timesheet);
        }

        [Test]
        public async Task ItShouldReturnAllUsers()
        {
            var userEmails = await ApiService.GetAllUsersAsync(_oc, CancellationToken.None)
                .Select(u => u.email)
                .ToListAsync();

            Assert.That(userEmails, Is.EquivalentTo(["jane.doe@example.com", "john.doe@example.com"]));
        }

        [Test]
        public async Task ItShouldReturnTotalMinutesForEachUser()
        {
            var totals = await ApiService.GetAllUsersAsync(_oc, CancellationToken.None)
                .Select(u => (u.email, u.totalMinutes))
                .ToListAsync();

            Assert.That(totals, Is.EquivalentTo([
                ("jane.doe@example.com", 3 * 15),
                ("john.doe@example.com", 0),
            ]));
        }
    }
}
