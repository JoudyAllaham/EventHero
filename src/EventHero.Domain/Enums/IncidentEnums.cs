namespace EventHero.Domain.Enums;

// The path of a report: New -> Approved -> Assigned -> InProgress -> Resolved -> Closed
// (or Rejected by the Admin)
public enum IncidentStatus
{
    New = 0,
    Approved = 1,
    Assigned = 2,
    InProgress = 3,
    Resolved = 4,
    Closed = 5,
    Rejected = 6
}

public enum IncidentPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

// Before = the visitor's photo of the problem. After = the field team's photo once it is fixed.
public enum ImageType
{
    Before = 0,
    After = 1
}

// Day 19: what the team is sent to do
public enum AssignmentKind
{
    Fix = 0,    // go and solve the problem
    Check = 1   // only go and look: is it real or fake?
}

// Is the team free to take a new report?
public enum TeamStatus
{
    Available = 0,
    Busy = 1,
    OffDuty = 2
}

// The path of one task given to a team (Day 11 adds the steps after Assigned)
public enum AssignmentStatus
{
    Assigned = 0,
    Accepted = 1,
    OnTheWay = 2,
    Arrived = 3,
    Resolved = 4,
    Cancelled = 5
}
