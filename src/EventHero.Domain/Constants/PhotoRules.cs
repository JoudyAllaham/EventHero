namespace EventHero.Domain.Constants;

// Day 19: does this type of report need a photo?
// A photo of a fire or a broken door helps a lot. In a fight or a medical case nobody should stop to take photos.
public enum PhotoRule
{
    NotNeeded = 0,
    Optional = 1,
    Required = 2
}

public static class PhotoRules
{
    public static PhotoRule For(string categoryName) => categoryName switch
    {
        "Fire or Smoke" or "Facility Damage" or "Cleaning" => PhotoRule.Required,
        "Security" or "Medical" => PhotoRule.NotNeeded,
        _ => PhotoRule.Optional // Lost Person, Crowd, Other
    };
}
