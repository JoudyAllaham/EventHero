namespace EventHero.Domain.Entities;

// One weather check at the venue (the "WeatherReadings" table), saved every 30 minutes
public class WeatherReading
{
    public int ReadingId { get; set; }
    public int EventId { get; set; }

    public double TemperatureC { get; set; }   // the real temperature
    public double FeelsLikeC { get; set; }     // how hot it feels (with humidity)
    public int HumidityPercent { get; set; }

    // true = it was above the limit (40°C) and a heat alert was sent
    public bool IsHeatAlert { get; set; }

    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;

    public Event? Event { get; set; }
}
