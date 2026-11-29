using System;
using System.Collections.Concurrent;
using Quarter.Core.Models;

namespace Quarter.Core.Repositories;

public interface IRepositoryFactory
{
    IUserRepository UserRepository();
    IProjectRepository ProjectRepository(IdOf<User> userId);
    IActivityRepository ActivityRepository(IdOf<User> userId);
    ITimesheetRepository TimesheetRepository(IdOf<User> userId);

    /// <summary>
    /// Read-only repository for querying timesheets statistics across all users.
    /// </summary>
    IGlobalTimesheetRepository GlobalTimesheetRepository();
}

public class InMemoryRepositoryFactory : IRepositoryFactory
{
    private readonly InMemoryUserRepository _userRepository = new();
    private readonly ConcurrentDictionary<IdOf<User>, IProjectRepository> _projectRepositories = new();
    private readonly ConcurrentDictionary<IdOf<User>, IActivityRepository> _activityRepositories = new();
    private readonly ConcurrentDictionary<IdOf<User>, ITimesheetRepository> _timesheetRepositories = new();
    private readonly InMemoryGlobalTimesheetRepository _globalTimesheetRepository;

    public InMemoryRepositoryFactory()
        => _globalTimesheetRepository = new InMemoryGlobalTimesheetRepository(_timesheetRepositories);

    public IUserRepository UserRepository()
        => _userRepository;

    public IProjectRepository ProjectRepository(IdOf<User> userId)
        => _projectRepositories.GetOrAdd(userId, _ => new InMemoryProjectRepository());

    public IActivityRepository ActivityRepository(IdOf<User> userId)
        => _activityRepositories.GetOrAdd(userId, _ => new InMemoryActivityRepository());

    public ITimesheetRepository TimesheetRepository(IdOf<User> userId)
        => _timesheetRepositories.GetOrAdd(userId, _ => new InMemoryTimesheetRepository());

    public IGlobalTimesheetRepository GlobalTimesheetRepository()
        => _globalTimesheetRepository;
}

public class PostgresRepositoryFactory(IPostgresConnectionProvider connectionProvider) : IRepositoryFactory
{
    private readonly Lazy<IUserRepository> _userRepository = new(() => new PostgresUserRepository(connectionProvider));
    private readonly Lazy<IGlobalTimesheetRepository> _globalTimesheetRepository = new(() => new PostgresGlobalTimesheetRepository(connectionProvider));

    public IUserRepository UserRepository()
        => _userRepository.Value;

    public IProjectRepository ProjectRepository(IdOf<User> userId)
        => new PostgresProjectRepository(connectionProvider, userId);

    public IActivityRepository ActivityRepository(IdOf<User> userId)
        => new PostgresActivityRepository(connectionProvider, userId);

    public ITimesheetRepository TimesheetRepository(IdOf<User> userId)
        => new PostgresTimesheetRepository(connectionProvider, userId);

    public IGlobalTimesheetRepository GlobalTimesheetRepository()
        => _globalTimesheetRepository.Value;
}
