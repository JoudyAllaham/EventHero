using EventHero.Application.Common;

namespace EventHero.Application.Trust;

// Day 19: "Is this report real?" We never trust one sign alone. Each sign adds or removes points,
// and the Admin sees the score with the reasons, then decides.
public class TrustDto
{
    public int IncidentId { get; set; }
    public int Score { get; set; }            // 0-100
    public string Level { get; set; } = "";   // High / Medium / Low / Fake
    public IList<TrustSignalDto> Signals { get; set; } = [];
}

public class TrustSignalDto
{
    public string Text { get; set; } = "";    // e.g. "2 more people reported the same thing nearby"
    public bool Good { get; set; }            // true = makes it more trusted
}

public interface ITrustService
{
    // The Admin of the event (or the Super Admin)
    Task<ServiceResult<TrustDto>> GetAsync(Caller caller, int incidentId);
}
