using System.ComponentModel.DataAnnotations;

namespace EventHero.Application.Users;

// What the Admin sees about a user
public class UserDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public int StrikeCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public IList<string> Roles { get; set; } = [];
}

// PATCH /api/users/{id}/status
public class UpdateUserStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }
}

public class UserResult
{
    public bool Succeeded { get; init; }
    public bool NotFound { get; init; }
    public bool Forbidden { get; init; }
    public UserDto? User { get; init; }
    public string? Error { get; init; }

    public static UserResult Ok(UserDto user) => new() { Succeeded = true, User = user };
    public static UserResult Missing() => new() { NotFound = true, Error = "User not found." };
    public static UserResult Deny(string error) => new() { Forbidden = true, Error = error };
}
