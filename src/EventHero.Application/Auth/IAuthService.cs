namespace EventHero.Application.Auth;

// The contract: WHAT the auth service can do. The HOW lives in Infrastructure (AuthService).
public interface IAuthService
{
    Task<AuthResult> RegisterVisitorAsync(RegisterRequest request);
    Task<AuthResult> CreateFieldTeamUserAsync(CreateFieldTeamUserRequest request);
    Task<AuthResult> LoginAsync(LoginRequest request);
    Task<AuthResult> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);

    // Profile
    Task<ProfileDto?> GetProfileAsync(int userId);
    Task<ProfileResult> UpdateProfileAsync(int userId, UpdateProfileRequest request);
    Task<ProfileResult> ChangePasswordAsync(int userId, ChangePasswordRequest request);
}
