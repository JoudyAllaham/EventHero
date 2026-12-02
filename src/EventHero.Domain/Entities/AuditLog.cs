namespace EventHero.Domain.Entities;

// A record of WHO did WHAT and WHEN (the "AuditLogs" table).
// It is for checking later (security and responsibility), not for the visitor.
public class AuditLog
{
    public int LogId { get; set; }

    public int? UserId { get; set; }

    // What happened, e.g. "AssignmentCreated", "AssignmentStatusChanged"
    public string Action { get; set; } = "";

    // Which thing changed, e.g. "Assignment" #3
    public string EntityName { get; set; } = "";
    public int EntityId { get; set; }

    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
