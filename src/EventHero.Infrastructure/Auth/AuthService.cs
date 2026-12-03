using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EventHero.Application.Auth;
using EventHero.Domain.Constants;
using EventHero.Domain.Entities;
using EventHero.Infrastructure.Data;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EventHero.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly EventHeroDbContext _db;
    private readonly JwtSettings _jwt;

    public AuthService(UserManager<ApplicationUser> users, EventHeroDbContext db, IOptions<JwtSettings> jwt)
    {
        _users = users;
        _db = db;
        _jwt = jwt.Value;
    }

    // Visitors register themselves and always get the Visitor role.
    public Task<AuthResult> RegisterVisitorAsync(RegisterRequest request) =>
        CreateUserAsync(request, Roles.Visitor);

    // Only the Admin calls this (checked in the controller).
    public Task<AuthResult> CreateFieldTeamUserAsync(CreateFieldTeamUserRequest request) =>
        CreateUserAsync(request, Roles.FieldTeam);

    public async Task<AuthResult> LoginAsync(LoginRequest request)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        // Same message for "wrong email" and "wrong password", so nobody can guess which emails exist.
        if (user == null || !await _users.CheckPasswordAsync(user, request.Password))
            return AuthResult.Fail("Wrong email or password.");
        if (!user.IsActive)
            return AuthResult.Fail(user.StrikeCount > 0
                ? "This account is blocked because it sent a false report. A team checked the spot and found nothing."
                : "This account is deactivated.");

        return AuthResult.Ok(await IssueTokensAsync(user));
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken)
    {
        var hash = Hash(refreshToken);
        var saved = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (saved == null || !saved.IsActive)
            return AuthResult.Fail("Refresh token is invalid or expired. Please log in again.");

        var user = await _users.FindByIdAsync(saved.UserId.ToString());
        if (user == null || !user.IsActive)
            return AuthResult.Fail("This account is deactivated.");

        saved.RevokedAt = DateTime.UtcNow; // each refresh token works only once (rotation)
        return AuthResult.Ok(await IssueTokensAsync(user));
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = Hash(refreshToken);
        var saved = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (saved is { RevokedAt: null })
        {
            saved.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    // ---------- profile ----------

    public async Task<ProfileDto?> GetProfileAsync(int userId)
    {
        var user = await _users.FindByIdAsync(userId.ToString());
        return user == null ? null : await ToProfileAsync(user);
    }

    public async Task<ProfileResult> UpdateProfileAsync(int userId, UpdateProfileRequest request)
    {
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user == null) return ProfileResult.Fail("User not found.");

        // The new phone must not belong to another account (one phone = one account).
        var phone = request.PhoneNumber.Replace(" ", "").Trim();
        if (await _users.Users.AnyAsync(u => u.PhoneNumber == phone && u.Id != userId))
            return ProfileResult.Fail("This phone number already has an account.");

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = phone;
        var updated = await _users.UpdateAsync(user);
        if (!updated.Succeeded) return ProfileResult.Fail(updated.Errors.Select(e => e.Description));

        return ProfileResult.Ok(await ToProfileAsync(user));
    }

    public async Task<ProfileResult> ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user == null) return ProfileResult.Fail("User not found.");

        // Identity checks the old password and hashes the new one.
        var changed = await _users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!changed.Succeeded) return ProfileResult.Fail(changed.Errors.Select(e => e.Description));

        // For safety: log out every other device (all refresh tokens stop working).
        var now = DateTime.UtcNow;
        await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));

        return ProfileResult.Ok();
    }

    // ---------- helpers ----------

    private async Task<ProfileDto> ToProfileAsync(ApplicationUser user) => new()
    {
        UserId = user.Id,
        FullName = user.FullName,
        Email = user.Email ?? "",
        PhoneNumber = user.PhoneNumber,
        Roles = await _users.GetRolesAsync(user),
        CreatedAt = user.CreatedAt
    };

    private async Task<AuthResult> CreateUserAsync(NewUserRequest request, string role)
    {
        if (await _users.FindByEmailAsync(request.Email) != null)
            return AuthResult.Fail("This email is already registered.");

        // One phone = one account: a blocked visitor can't come back with a new email.
        var phone = request.PhoneNumber.Replace(" ", "").Trim();
        if (await _users.Users.AnyAsync(u => u.PhoneNumber == phone))
            return AuthResult.Fail("This phone number already has an account.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName.Trim(),
            PhoneNumber = phone
        };

        var created = await _users.CreateAsync(user, request.Password); // Identity hashes the password
        if (!created.Succeeded)
            return AuthResult.Fail(created.Errors.Select(e => e.Description));

        await _users.AddToRoleAsync(user, role);
        return AuthResult.Ok(await IssueTokensAsync(user));
    }

    private async Task<AuthResponse> IssueTokensAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        var expires = DateTime.UtcNow.AddMinutes(_jwt.AccessTokenMinutes);

        // What the access token says about the user
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? ""),
            new(ClaimTypes.Name, user.FullName)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });

        // Refresh token: 64 random bytes. The user gets the real value, the database gets only the hash.
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = Hash(refreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays)
        });
        await _db.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = expires,
            RefreshToken = refreshToken,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? "",
            Roles = roles
        };
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
