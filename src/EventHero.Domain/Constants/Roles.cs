namespace EventHero.Domain.Constants;

// The 4 roles in EventHero. Used in [Authorize(Roles = ...)] so we never mistype a role name.
public static class Roles
{
    public const string Visitor = "Visitor";
    public const string Admin = "Admin";           // runs ONE event
    public const string FieldTeam = "FieldTeam";
    public const string SuperAdmin = "SuperAdmin"; // creates events and gives each event its Admin

    // For [Authorize]: either kind of admin
    public const string AnyAdmin = Admin + "," + SuperAdmin;

    public static readonly string[] All = [Visitor, Admin, FieldTeam, SuperAdmin];
}
