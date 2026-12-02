namespace EventHero.Domain.Enums;

// The kinds of events EventHero works for.
// "Other" is first (0) on purpose: it is the default, so an event saved as a Match always stays a Match.
public enum EventType
{
    Other = 0,
    Match = 1,
    Concert = 2,
    Festival = 3,
    Expo = 4,
    Marathon = 5
}
