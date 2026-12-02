namespace EventHero.Application.Users;

public interface IUserService
{
    Task<IList<UserDto>> GetAllAsync(string? search, string? role);
    Task<UserDto?> GetByIdAsync(int id);

    // Activate or deactivate an account. callerId/callerIsSuperAdmin = who is doing it.
    Task<UserResult> SetActiveAsync(int id, bool isActive, int callerId, bool callerIsSuperAdmin);
}
