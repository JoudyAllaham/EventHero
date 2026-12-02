using System.Net;
using System.Text.Json;
using EventHero.Application.Ai;
using EventHero.Application.Common;
using EventHero.Infrastructure.Ai;
using EventHero.Infrastructure.Integrations;
using EventHero.Infrastructure.Notifications;
using EventHero.Infrastructure.Weather;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventHero.Tests;

// Day 18, part 3: what happens when Gemini, Brevo, Open-Meteo or the map is down (with a pretend internet)
public class OutsideServicesTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => (string?)v.Value)).Build();

    private static GeminiAiClient Gemini(FakeInternet net, bool withKey = true) =>
        new(net.Client(), withKey ? Config(("Ai:ApiKey", "test-key"), ("Ai:RetryDelayMs", "0")) : Config(), NullLogger<GeminiAiClient>.Instance);

    private static string GeminiAnswer(object answer) =>
        JsonSerializer.Serialize(new { candidates = new[] { new { content = new { parts = new[] { new { text = JsonSerializer.Serialize(answer) } } } } } });

    private static BrevoEmailSender Brevo(FakeInternet net, bool withKey = true) =>
        new(net.Client(), withKey ? Config(("Email:ApiKey", "test-key"), ("Email:SenderEmail", "from@x.test")) : Config(), NullLogger<BrevoEmailSender>.Instance);

    private static OpenMeteoClient Weather(FakeInternet net) => new(net.Client(), NullLogger<OpenMeteoClient>.Instance);

    public static TheoryData<string> Problems => ["down", "slow", "503", "garbage", "empty"];

    private static FakeInternet Problem(string kind) => kind switch
    {
        "down" => FakeInternet.IsDown(),
        "slow" => FakeInternet.IsTooSlow(),
        "503" => FakeInternet.Says(HttpStatusCode.ServiceUnavailable),
        "garbage" => FakeInternet.Says(HttpStatusCode.OK, "<html>hello</html>"),
        _ => FakeInternet.Says(HttpStatusCode.OK, "{\"candidates\":[]}")
    };

    // ---------- Gemini ----------

    [Theory, MemberData(nameof(Problems))]
    public async Task Gemini_problem_gives_no_answer_and_no_crash(string kind)
    {
        Assert.Null(await Gemini(Problem(kind)).ClassifyAsync("t", "d", ["Medical"]));
        Assert.Null(await Gemini(Problem(kind)).PrioritizeAsync("t", "d"));
        Assert.Null(await Gemini(Problem(kind)).SummarizeAsync("t", "d"));
        Assert.Null(await Gemini(Problem(kind)).CompareAsync("t", "d", [new CompareItem(1, "t", "d")]));
    }

    // Day 19 fix: busy once, then fine -> we still get the answer
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(null)] // no answer at all
    public async Task Gemini_busy_once_is_tried_again(HttpStatusCode? firstAnswer)
    {
        var calls = 0;
        var net = new FakeInternet(_ =>
        {
            if (++calls == 1)
                return firstAnswer == null ? throw new TaskCanceledException("slow") : new HttpResponseMessage(firstAnswer.Value);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(GeminiAnswer(new { summary = "Bag alone in the food lane" })) };
        });
        Assert.Equal("Bag alone in the food lane", (await Gemini(net).SummarizeAsync("t", "d"))!.Summary);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Gemini_is_tried_only_twice_and_a_wrong_key_is_not_retried()
    {
        var calls = 0;
        Assert.Null(await Gemini(new FakeInternet(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable); })).SummarizeAsync("t", "d"));
        Assert.Equal(2, calls);

        calls = 0;
        Assert.Null(await Gemini(new FakeInternet(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.Unauthorized); })).SummarizeAsync("t", "d"));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Gemini_answer_is_read()
    {
        var net = FakeInternet.Says(HttpStatusCode.OK, GeminiAnswer(new { priority = "Critical", confidence = 5, reason = "child" }));
        var r = (await Gemini(net).PrioritizeAsync("Lost child", "alone"))!;
        Assert.Equal("Critical", r.Priority);
        Assert.Equal(1, r.Confidence); // never above 1
    }

    [Fact]
    public async Task Gemini_gets_no_phone_or_email_and_the_key_is_not_in_the_url()
    {
        var net = FakeInternet.Says(HttpStatusCode.OK, GeminiAnswer(new { summary = "ok" }));
        await Gemini(net).SummarizeAsync("Help", "Call me +974 5000 1234 or mum@mail.com");
        Assert.DoesNotContain("5000", net.Body);
        Assert.DoesNotContain("mum@mail.com", net.Body);
        Assert.DoesNotContain("test-key", net.Request!.RequestUri!.ToString());
        Assert.Equal("test-key", net.Request.Headers.GetValues("x-goog-api-key").Single());
    }

    [Fact]
    public async Task Gemini_without_a_key_calls_nobody()
    {
        var net = FakeInternet.IsDown();
        Assert.Null(await Gemini(net, withKey: false).SummarizeAsync("t", "d"));
        Assert.Null(net.Request);
    }

    // ---------- Brevo ----------

    [Theory]
    [InlineData("down")]
    [InlineData("slow")]
    [InlineData("503")]
    public async Task Brevo_problem_is_false_and_no_crash(string kind)
    {
        Assert.False(await Brevo(Problem(kind)).SendAsync("a@x.test", "A", "s", "h"));
        Assert.False(await Brevo(Problem(kind)).CheckAsync());
    }

    [Fact]
    public async Task Brevo_sends_and_without_a_key_calls_nobody()
    {
        Assert.True(await Brevo(FakeInternet.Says(HttpStatusCode.Created)).SendAsync("a@x.test", "A", "s", "h"));
        var net = FakeInternet.IsDown();
        Assert.False(await Brevo(net, withKey: false).SendAsync("a@x.test", "A", "s", "h"));
        Assert.Null(net.Request);
    }

    // ---------- Open-Meteo ----------

    [Theory, MemberData(nameof(Problems))]
    public async Task Weather_problem_gives_no_answer_and_no_crash(string kind) =>
        Assert.Null(await Weather(Problem(kind)).GetCurrentAsync(25.4, 51.5));

    [Fact]
    public async Task Weather_answer_is_read()
    {
        var net = FakeInternet.Says(HttpStatusCode.OK, "{\"current\":{\"temperature_2m\":41.5,\"apparent_temperature\":47,\"relative_humidity_2m\":60}}");
        var w = (await Weather(net).GetCurrentAsync(25.4, 51.5))!;
        Assert.Equal((41.5, 47, 60), (w.TemperatureC, w.FeelsLikeC, w.HumidityPercent));
    }

    [Fact]
    public async Task Heat_alert_is_sent_once_in_two_hours()
    {
        using var t = new TestDb();
        var net = FakeInternet.Says(HttpStatusCode.OK, "{\"current\":{\"temperature_2m\":42,\"apparent_temperature\":47,\"relative_humidity_2m\":60}}");
        var notify = new NotificationService(t.Db, Brevo(FakeInternet.IsDown(), withKey: false), new NoPush(),
            new DuplicateService(t.Db, new FakeAi()), NullLogger<NotificationService>.Instance);
        var service = new WeatherService(t.Db, Weather(net), notify, Config(), NullLogger<WeatherService>.Instance);

        Assert.True((await service.CheckEventAsync(1)).Value!.IsHeatAlert);
        await service.CheckEventAsync(1);

        Assert.Equal(2, t.Db.Notifications.Count()); // one medic + the Admin, only the first time
    }

    [Fact]
    public async Task Weather_down_is_a_clear_message()
    {
        using var t = new TestDb();
        var service = new WeatherService(t.Db, Weather(FakeInternet.IsDown()), null!, Config(), NullLogger<WeatherService>.Instance);
        Assert.Equal(ServiceError.BadRequest, (await service.CheckEventAsync(1)).ErrorType);
        Assert.Empty(t.Db.WeatherReadings);
    }

    // ---------- all services together (also the map) ----------

    private class OneClient(FakeInternet net) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(net, disposeHandler: false);
    }

    [Fact]
    public async Task Check_page_works_when_everything_is_down()
    {
        var list = await new IntegrationCheckService(Gemini(FakeInternet.IsDown()), Brevo(FakeInternet.IsDown()),
            Weather(FakeInternet.IsDown()), new OneClient(FakeInternet.IsDown())).CheckAllAsync();
        Assert.Equal(5, list.Count);
        Assert.All(list, s => Assert.False(s.Working));
        Assert.All(list, s => Assert.Contains("If down", s.Message)); // every service says its backup plan
    }
}
