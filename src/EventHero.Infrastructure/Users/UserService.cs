using EventHero.Application.Users;
using EventHero.Domain.Constants;
using EventHero.Infrastructure.Data;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Users;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly EventHeroDbContext _db;

    public UserService(UserManager<ApplicationUser> users, EventHeroDbContext db)
    {
        _users = users;
        _db = db;
    }

    public async Task<IList<UserDto>> GetAllAsync(string? search, string? role)
    {
        IEnumerable<ApplicationUser> list = string.IsNullOrWhiteSpace(role)
            ? await _users.Users.OrderBy(u => u.FullName).ToListAsync()
            : (await _users.GetUsersInRoleAsync(role)).OrderBy(u => u.FullName);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            list = list.Where(u => u.FullName.Contains(s, StringComparison.OrdinalIgnoreCase)
                                || (u.Email ?? "").Contains(s, StringComparison.OrdinalIgnoreCase)
                                || (u.PhoneNumber ?? "").Contains(s));
        }

        var result = new List<UserDto>();
        foreach (var u in list)
            result.Add(await ToDtoAsync(u));
        return result;
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        var user = await _users.FindByIdAsync(id.ToString());
        return user == null ? null : await ToDtoAsync(user);
    }

    public async Task<UserResult> SetActiveAsync(int id, bool isActive, int callerId, bool callerIsSuperAdmin)
    {
        var user = await _users.FindByIdAsync(id.ToString());
        if (user == null) return UserResult.Missing();
        if (user.Id == callerId) return UserResult.Deny("You can't change your own account status.");

        // An Admin can block visitors and field teams. Only the Super Admin can block admins.
        var roles = await _users.GetRolesAsync(user);
        if (!callerIsSuperAdmin && (roles.Contains(Roles.Admin) || roles.Contains(Roles.SuperAdmin)))
            return UserResult.Deny("Only the Super Admin can change an admin account.");

        user.IsActive = isActive;
        if (isActive) user.StrikeCount = 0; // a fresh start when the account is turned back on
        await _users.UpdateAsync(user);

        // A blocked user is logged out: their refresh tokens stop working now.
        if (!isActive)
        {
            var now = DateTime.UtcNow;
            await _db.RefreshTokens
                .Where(t => t.UserId == user.Id && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
        }

        return UserResult.Ok(await ToDtoAsync(user));
    }

    private async Task<UserDto> ToDtoAsync(ApplicationUser u) => new()
    {
        UserId = u.Id,
        FullName = u.FullName,
        Email = u.Email ?? "",
        PhoneNumber = u.PhoneNumber,
        IsActive = u.IsActive,
        StrikeCount = u.StrikeCount,
        CreatedAt = u.CreatedAt,
        Roles = await _users.GetRolesAsync(u)
    };
}
