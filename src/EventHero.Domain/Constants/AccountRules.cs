namespace EventHero.Domain.Constants;

public static class AccountRules
{
    // After this many rejected (fake) reports, the visitor's account is blocked.
    public const int MaxStrikes = 3;
}
