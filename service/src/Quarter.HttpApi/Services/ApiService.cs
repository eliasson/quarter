using System.Runtime.CompilerServices;
using Quarter.Core.Models;
using Quarter.Core.Queries;
using Quarter.Core.Repositories;
using Quarter.Core.Utils;
using Quarter.HttpApi.Resources;

namespace Quarter.HttpApi.Services;

public interface IApiService
{
    IAsyncEnumerable<ProjectResourceOutput> ProjectsForUserAsync(OperationContext oc, CancellationToken ct);
    Task<ProjectResourceOutput> CreateProjectAsync(CreateProjectResourceInput input, OperationContext oc, CancellationToken ct);
    Task<ProjectResourceOutput> UpdateProjectAsync(IdOf<Project> projectId, UpdateProjectResourceInput input, OperationContext oc, CancellationToken ct);
    Task DeleteProjectAsync(IdOf<Project> projectId, OperationContext oc, CancellationToken ct);

    IAsyncEnumerable<ActivityResourceOutput> ActivitiesForProject(IdOf<Project> projectId, OperationContext oc, CancellationToken ct);
    Task<ActivityResourceOutput> CreateActivityAsync(IdOf<Project> projectId, CreateActivityResourceInput input, OperationContext oc, CancellationToken ct);
    Task<ActivityResourceOutput> UpdateActivityAsync(IdOf<Project> projectId, IdOf<Activity> activityId, UpdateActivityResourceInput input, OperationContext oc, CancellationToken ct);
    Task DeleteActivityAsync(IdOf<Project> projectId, IdOf<Activity> activityId, OperationContext oc, CancellationToken ct);

    Task<TimesheetResourceOutput> GetTimesheetAsync(Date date, OperationContext oc, CancellationToken ct);
    Task<TimesheetResourceOutput> UpdateTimesheetAsync(TimesheetResourceInput input, OperationContext oc, CancellationToken ct);
    Task<TimesheetsResourceOutput> GetTimesheetsForMonthAsync(Date firstDayOfMonth, OperationContext oc, CancellationToken ct);

    Task<ProjectAndActivitiesResourceOutput> GetAllProjectsAndActivitiesForUserAsync(OperationContext oc, CancellationToken ct);

    IAsyncEnumerable<UserListItemResourceOutput> GetAllUsersAsync(OperationContext oc, CancellationToken ct);

    Task<UserResourceOutput> GetCurrentUserAsync(OperationContext oc, CancellationToken ct);

    Task<UserResourceOutput> CreateUserAsync(CreateUserResourceInput input, OperationContext oc, CancellationToken ct);

    Task<WeeklyReportResourceOutput> GetWeeklyReportAsync(Date date, OperationContext oc, CancellationToken ct);
}

public class ApiService(IRepositoryFactory repositoryFactory, IQueryHandler queryHandler) : IApiService
{
    public IAsyncEnumerable<ProjectResourceOutput> ProjectsForUserAsync(OperationContext oc, CancellationToken ct)
    {
        var projectRepository = repositoryFactory.ProjectRepository(oc.UserId);
        return projectRepository.GetAllAsync(ct).Select(ProjectResourceOutput.From);
    }

    public async Task<ProjectResourceOutput> CreateProjectAsync(CreateProjectResourceInput input, OperationContext oc, CancellationToken ct)
    {
        var project = new Project(input.name!, input.description ?? string.Empty);
        project = await repositoryFactory.ProjectRepository(oc.UserId).CreateAsync(project, ct);
        return ProjectResourceOutput.From(project);
    }

    public async Task<ProjectResourceOutput> UpdateProjectAsync(IdOf<Project> projectId, UpdateProjectResourceInput input, OperationContext oc, CancellationToken ct)
    {
        var project = await repositoryFactory.ProjectRepository(oc.UserId).UpdateByIdAsync(projectId, existing =>
        {
            if (input.name is not null) existing.Name = input.name;
            if (input.description is not null) existing.Description = input.description;
            if (input.isArchived is {} isArchived) existing.IsArchived = isArchived;
            return existing;
        }, ct);
        return ProjectResourceOutput.From(project);
    }

    public Task DeleteProjectAsync(IdOf<Project> projectId, OperationContext oc, CancellationToken ct)
    {
        return repositoryFactory.ProjectRepository(oc.UserId).RemoveByIdAsync(projectId, ct);
    }

    public IAsyncEnumerable<ActivityResourceOutput> ActivitiesForProject(IdOf<Project> projectId, OperationContext oc, CancellationToken ct)
    {
        var activityRepository = repositoryFactory.ActivityRepository(oc.UserId);
        return activityRepository.GetAllForProjectAsync(projectId, ct).Select(ActivityResourceOutput.From);
    }

    public async Task<ActivityResourceOutput> CreateActivityAsync(IdOf<Project> projectId, CreateActivityResourceInput input, OperationContext oc, CancellationToken ct)
    {
        await EnsureProjectExistsAsync(projectId, oc, ct);

        var activityRepository = repositoryFactory.ActivityRepository(oc.UserId);
        var activity = await activityRepository.CreateAsync(input.ToActivity(projectId), ct);

        return ActivityResourceOutput.From(activity);
    }

    public async Task<ActivityResourceOutput> UpdateActivityAsync(IdOf<Project> projectId, IdOf<Activity> activityId, UpdateActivityResourceInput input, OperationContext oc, CancellationToken ct)
    {
        await EnsureProjectExistsAsync(projectId, oc, ct);

        var activityRepository = repositoryFactory.ActivityRepository(oc.UserId);
        var activity = await activityRepository.UpdateByIdAsync(activityId, existing =>
        {
            if (input.name is not null) existing.Name = input.name;
            if (input.description is not null) existing.Description = input.description;
            if (input.color is not null) existing.Color = Color.FromHexString(input.color);
            if (input.isArchived is {} isArchived) existing.IsArchived = isArchived;
            return existing;
        }, ct);

        return ActivityResourceOutput.From(activity);
    }

    public async Task DeleteActivityAsync(IdOf<Project> projectId, IdOf<Activity> activityId, OperationContext oc, CancellationToken ct)
    {
        await EnsureProjectExistsAsync(projectId, oc, ct);

        var activityRepository = repositoryFactory.ActivityRepository(oc.UserId);
        await activityRepository.RemoveByIdAsync(activityId, ct);
    }

    public async Task<TimesheetResourceOutput> GetTimesheetAsync(Date date, OperationContext oc, CancellationToken ct)
    {
        var timesheet = await repositoryFactory.TimesheetRepository(oc.UserId).GetOrNewTimesheetAsync(date, ct);
        return TimesheetResourceOutput.From(timesheet);
    }

    public async Task<TimesheetResourceOutput> UpdateTimesheetAsync(TimesheetResourceInput input, OperationContext oc, CancellationToken ct)
    {
        var date = input.ToDate();
        var repository = repositoryFactory.TimesheetRepository(oc.UserId);
        var timesheet = await repository.GetOrNewTimesheetAsync(date, ct);
        timesheet = await repository.UpdateByIdAsync(timesheet.Id, ts =>
        {
            // TODO: Support erase as well
            foreach (var slot in input.ToSlots())
                ts.Register(slot);
            return ts;
        }, ct);

        return TimesheetResourceOutput.From(timesheet);
    }

    public async Task<TimesheetsResourceOutput> GetTimesheetsForMonthAsync(Date firstDayOfMonth, OperationContext oc, CancellationToken ct)
    {
        var timesheets = await repositoryFactory
            .TimesheetRepository(oc.UserId)
            .GetTimesheetsForMonthAsync(firstDayOfMonth.Year(), firstDayOfMonth.Month(), ct);

        return TimesheetsResourceOutput.From(timesheets);
    }

    public async Task<ProjectAndActivitiesResourceOutput> GetAllProjectsAndActivitiesForUserAsync(OperationContext oc, CancellationToken ct)
    {
        var projects = await repositoryFactory.ProjectRepository(oc.UserId).GetAllAsync(ct).ToListAsync(ct);
        var activities = await repositoryFactory.ActivityRepository(oc.UserId).GetAllAsync(ct).ToListAsync(ct);
        var projectResources = projects.Select(ProjectResourceOutput.From).ToList();
        var activitiesResources = activities.Select(ActivityResourceOutput.From).ToList();

        return new ProjectAndActivitiesResourceOutput(projectResources, activitiesResources);
    }

    public async IAsyncEnumerable<UserListItemResourceOutput> GetAllUsersAsync(OperationContext oc, [EnumeratorCancellation] CancellationToken ct)
    {
        var userRepository = repositoryFactory.UserRepository();
        var lastLogins = await userRepository.GetLastLoginsAsync(ct);
        var totalMinutes = await queryHandler.ExecuteAsync(new TotalMinutesPerUserQuery(), oc, ct);

        await foreach (var user in userRepository.GetAllAsync(ct))
        {
            UtcDateTime? lastLogin = lastLogins.TryGetValue(user.Id, out var ts) ? ts : null;
            yield return UserListItemResourceOutput.From(user, lastLogin, totalMinutes.GetValueOrDefault(user.Id, 0));
        }
    }

    public async Task<UserResourceOutput> GetCurrentUserAsync(OperationContext oc, CancellationToken ct)
    {
        var user = await repositoryFactory.UserRepository().GetByIdAsync(oc.UserId, ct);
        return UserResourceOutput.From(user);
    }

    public async Task<UserResourceOutput> CreateUserAsync(CreateUserResourceInput input, OperationContext oc, CancellationToken ct)
    {
        var createdUser = await repositoryFactory.UserRepository().CreateAsync(input.AsValidatedUser(), ct);
        return UserResourceOutput.From(createdUser);
    }

    public async Task<WeeklyReportResourceOutput> GetWeeklyReportAsync(Date date, OperationContext oc, CancellationToken ct)
    {
        var report = await queryHandler.ExecuteAsync(new WeeklyReportQuery(date), oc, ct);
        return WeeklyReportResourceOutput.From(report);
    }

    private async Task EnsureProjectExistsAsync(IdOf<Project> projectId, OperationContext oc, CancellationToken ct)
    {
        // This will throw if the project does not exist (which is also the case if the user does not own the given project ID)
        _ = await repositoryFactory.ProjectRepository(oc.UserId).GetByIdAsync(projectId, ct);
    }
}
