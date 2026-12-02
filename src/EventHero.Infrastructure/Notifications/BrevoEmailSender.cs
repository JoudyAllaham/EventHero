using System.Net.Http.Json;
using EventHero.Application.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EventHero.Infrastructure.Notifications;

// Sends emails with the Brevo REST API (free plan: 300 emails/day).
// A typed HttpClient, like the Gemini client (see DependencyInjection.cs).
public class BrevoEmailSender : IEmailSender
{
    private readonly HttpClient _http;
    private readonly ILogger<BrevoEmailSender> _logger;
    private readonly string? _apiKey;
    private readonly string? _senderEmail;
    private readonly string _senderName;

    public BrevoEmailSender(HttpClient http, IConfiguration config, ILogger<BrevoEmailSender> logger)
    {
        _http = http;
        _logger = logger;
        _apiKey = config["Email:ApiKey"];           // User Secrets, never appsettings.json
        _senderEmail = config["Email:SenderEmail"]; // must be a sender verified in Brevo
        _senderName = config["Email:SenderName"] ?? "EventHero";
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey) && !string.IsNullOrWhiteSpace(_senderEmail);

    public async Task<bool> SendAsync(string toEmail, string toName, string subject, string html, CancellationToken ct = default)
    {
        if (!IsConfigured) return false;

        var body = new
        {
            sender = new { name = _senderName, email = _senderEmail },
            to = new[] { new { email = toEmail, name = toName } },
            subject,
            htmlContent = html
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "smtp/email") { Content = JsonContent.Create(body) };
            request.Headers.Add("api-key", _apiKey); // the key goes in a header
            using var response = await _http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return true;

            _logger.LogWarning("Brevo answered {Status}", (int)response.StatusCode);
            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Email could not be sent");
            return false;
        }
    }

    // GET account: answers 200 only if the key is valid. Nothing is sent.
    public async Task<bool> CheckAsync(CancellationToken ct = default)
    {
        if (!IsConfigured) return false;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "account");
            request.Headers.Add("api-key", _apiKey);
            using var response = await _http.SendAsync(request, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }
}
