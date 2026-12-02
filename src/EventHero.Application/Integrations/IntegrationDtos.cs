namespace EventHero.Application.Integrations;

// The result of testing one outside service
public class IntegrationStatusDto
{
    public string Name { get; set; } = "";        // e.g. "Gemini (AI)"
    public bool Configured { get; set; }          // has its key / settings
    public bool Working { get; set; }             // answered correctly now
    public long Milliseconds { get; set; }        // how long it took
    public string Message { get; set; } = "";     // what happens if it is down (the fallback)
}

public interface IIntegrationCheckService
{
    // Calls every outside service once with a real request and says which ones work
    Task<IList<IntegrationStatusDto>> CheckAllAsync();
}
