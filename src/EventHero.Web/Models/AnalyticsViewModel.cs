using EventHero.Application.Analytics;
using EventHero.Application.Events;

namespace EventHero.Web.Models;

public class AnalyticsViewModel
{
    public int? EventId { get; set; }
    public IList<EventDto> Events { get; set; } = [];
    public AnalyticsDto? Data { get; set; }
    public string? Error { get; set; }

    // Day 19: visitor satisfaction (the stars visitors gave the teams), one entry per event shown
    public IList<EventHero.Application.Reviews.EventReviewsDto> Reviews { get; set; } = [];
}
