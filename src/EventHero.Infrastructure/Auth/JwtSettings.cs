namespace EventHero.Infrastructure.Auth;

// Read from the "Jwt" section in appsettings.json
public class JwtSettings
{
    public string Issuer { get; set; } = "EventHero.API";
    public string Audience { get; set; } = "EventHero.Web";
    public string Key { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 7;
}
