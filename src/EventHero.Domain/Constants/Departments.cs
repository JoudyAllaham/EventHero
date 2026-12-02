namespace EventHero.Domain.Constants;

// Day 19: which department handles each type of report.
// Fire, crowd and anything else go to Security. Broken things go to Cleaning (cleaning and repairs).
public static class Departments
{
    public static string For(string categoryName) => categoryName switch
    {
        "Fire or Smoke" or "Crowd / Congestion" or "Other" => "Security",
        "Facility Damage" => "Cleaning",
        _ => categoryName
    };
}
