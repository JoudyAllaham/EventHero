using System.ComponentModel.DataAnnotations;

namespace EventHero.Application.Auth;

// DTOs = the shapes of the JSON that goes in and out of the Auth API.

// Visitor sign-up. The ticket is added per event (Day 5), not here.
public class RegisterRequest : NewUserRequest { }

// Admin creates a field team member
public class CreateFieldTeamUserRequest : NewUserRequest { }

public class NewUserRequest
{
    [Required, StringLength(100, MinimumLength = 3)]
    public string FullName { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    // Required and unique: one phone = one account
    [Required, Phone, StringLength(20, MinimumLength = 8)]
    public string PhoneNumber { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = "";
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = "";
}

// ---------- Profile (Module 1: view / edit profile, change password) ----------

public class ProfileDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public IList<string> Roles { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}

// The user can change their name and phone. Email and role are not changed here.
public class UpdateProfileRequest
{
    [Required, StringLength(100, MinimumLength = 3)]
    public string FullName { get; set; } = "";

    [Required, Phone, StringLength(20, MinimumLength = 8)]
    public string PhoneNumber { get; set; } = "";
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = "";
}

public class ProfileResult
{
    public bool Succeeded { get; init; }
    public ProfileDto? Profile { get; init; }
    public IEnumerable<string> Errors { get; init; } = [];

    public static ProfileResult Ok(ProfileDto? profile = null) => new() { Succeeded = true, Profile = profile };
    public static ProfileResult Fail(params string[] errors) => new() { Succeeded = false, Errors = errors };
    public static ProfileResult Fail(IEnumerable<string> errors) => new() { Succeeded = false, Errors = errors };
}

public class AuthResponse
{
    public string AccessToken { get; set; } = "";
    public DateTime AccessTokenExpiresAt { get; set; }
    public string RefreshToken { get; set; } = "";
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public IList<string> Roles { get; set; } = [];
}

public class AuthResult
{
    public bool Succeeded { get; init; }
    public AuthResponse? Response { get; init; }
    public IEnumerable<string> Errors { get; init; } = [];

    public static AuthResult Ok(AuthResponse response) => new() { Succeeded = true, Response = response };
    public static AuthResult Fail(params string[] errors) => new() { Succeeded = false, Errors = errors };
    public static AuthResult Fail(IEnumerable<string> errors) => new() { Succeeded = false, Errors = errors };
}
