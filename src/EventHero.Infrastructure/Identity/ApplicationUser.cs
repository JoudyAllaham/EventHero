using Microsoft.AspNetCore.Identity;

namespace EventHero.Infrastructure.Identity;

// Our user = the ready Identity user (Email, PasswordHash, PhoneNumber...) + our own extra columns.
public class ApplicationUser : IdentityUser<int>
{
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // PhoneNumber (from IdentityUser) is unique: one phone = one account for all events.
    // The ticket is saved per event (Day 5), not on the account.

    // Number of rejected (fake) reports in ANY event. 3 strikes = blocked.
    public int StrikeCount { get; set; }
}