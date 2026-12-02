using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using EventHero.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace EventHero.Web.Services;

// The answer of one API call, ready for a page
public record ApiResult<T>(bool Ok, HttpStatusCode Status, T? Data, string? Error)
{
    public bool NeedsLogin => Status == HttpStatusCode.Unauthorized;
}

// Day 15: the website talks to EventHero.API with HttpClient (server to server).
// It adds the logged-in user's JWT token to every call, and renews the token when it is about to end.
public class ApiClient
{
    public const string AccessTokenClaim = "access_token";
    public const string RefreshTokenClaim = "refresh_token";
    public const string ExpiresAtClaim = "expires_at";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() } // the API sends "Critical", not 3
    };

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _ctx;

    public ApiClient(HttpClient http, IHttpContextAccessor ctx)
    {
        _http = http;
        _ctx = ctx;
    }

    public Task<ApiResult<T>> GetAsync<T>(string path) => SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Get, path));

    public Task<ApiResult<T>> PostAsync<T>(string path, object? body) =>
        SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Post, path) { Content = body == null ? null : JsonContent.Create(body, options: Json) });

    public Task<ApiResult<T>> PutAsync<T>(string path, object? body) =>
        SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Put, path) { Content = body == null ? null : JsonContent.Create(body, options: Json) });

    public Task<ApiResult<T>> DeleteAsync<T>(string path) => SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Delete, path));

    public Task<ApiResult<T>> PatchAsync<T>(string path, object? body) =>
        SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Patch, path) { Content = body == null ? null : JsonContent.Create(body, options: Json) });

    // multipart/form-data (photos). The content is built again if the call is retried.
    public Task<ApiResult<T>> PostFormAsync<T>(string path, Func<MultipartFormDataContent> form) =>
        SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Post, path) { Content = form() });

    // A file (a report photo), streamed back to the browser by the website
    public async Task<HttpResponseMessage> GetRawAsync(string path)
    {
        await EnsureFreshTokenAsync();
        return await SendOnceAsync(() => new HttpRequestMessage(HttpMethod.Get, path), anonymous: false);
    }

    // ---------- login ----------

    public async Task<ApiResult<AuthResponse>> LoginAsync(string email, string password)
    {
        var result = await SendAsync<AuthResponse>(() => new HttpRequestMessage(HttpMethod.Post, "api/auth/login")
        { Content = JsonContent.Create(new LoginRequest { Email = email, Password = password }) }, anonymous: true);
        if (result.Ok) await SignInAsync(result.Data!);
        return result;
    }

    public async Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest request)
    {
        var result = await SendAsync<AuthResponse>(() => new HttpRequestMessage(HttpMethod.Post, "api/auth/register")
        { Content = JsonContent.Create(request) }, anonymous: true);
        if (result.Ok) await SignInAsync(result.Data!);
        return result;
    }

    // The JWT lives 30 minutes. A minute before the end, we get a new one with the refresh token.
    public async Task EnsureFreshTokenAsync()
    {
        var user = _ctx.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true) return;

        var expires = user.FindFirstValue(ExpiresAtClaim);
        if (expires != null && DateTime.TryParse(expires, null, System.Globalization.DateTimeStyles.RoundtripKind, out var at)
            && at > DateTime.UtcNow.AddMinutes(1)) return;

        await RefreshAsync();
    }

    // ---------- helpers ----------

    private async Task<bool> RefreshAsync()
    {
        var refresh = _ctx.HttpContext?.User.FindFirstValue(RefreshTokenClaim);
        if (string.IsNullOrEmpty(refresh)) return false;

        using var response = await SendOnceAsync(() => new HttpRequestMessage(HttpMethod.Post, "api/auth/refresh-token")
        { Content = JsonContent.Create(new RefreshRequest { RefreshToken = refresh }) }, anonymous: true);
        if (!response.IsSuccessStatusCode) return false;

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        if (auth == null) return false;
        await SignInAsync(auth);
        return true;
    }

    private async Task<ApiResult<T>> SendAsync<T>(Func<HttpRequestMessage> make, bool anonymous = false)
    {
        if (!anonymous) await EnsureFreshTokenAsync();

        using var response = await SendOnceAsync(make, anonymous);
        if (response.StatusCode == HttpStatusCode.Unauthorized && !anonymous && await RefreshAsync())
        {
            using var retry = await SendOnceAsync(make, anonymous); // the token was renewed: try once more
            return await ReadAsync<T>(retry);
        }
        // Day 17: remember it, so ANY page that got a 401 goes to the login page (see LoginEndedFilter)
        if (response.StatusCode == HttpStatusCode.Unauthorized && !anonymous && _ctx.HttpContext != null)
            _ctx.HttpContext.Items[LoginEndedFilter.Key] = true;
        return await ReadAsync<T>(response);
    }

    private async Task<HttpResponseMessage> SendOnceAsync(Func<HttpRequestMessage> make, bool anonymous)
    {
        var request = make();
        if (!anonymous) AddToken(request);
        try
        {
            return await _http.SendAsync(request);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // The API is not running or too slow: answer like a server error, the page shows a message
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            {
                Content = JsonContent.Create(new { error = "The EventHero service is not reachable. Please try again." })
            };
        }
    }

    private void AddToken(HttpRequestMessage request)
    {
        var token = _ctx.HttpContext?.User.FindFirstValue(AccessTokenClaim);
        if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode)
        {
            var data = string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<T>(text, Json);
            return new ApiResult<T>(true, response.StatusCode, data, null);
        }
        return new ApiResult<T>(false, response.StatusCode, default, ReadError(text, response.StatusCode));
    }

    // The API sends { error }, { errors: [...] } or { error, fields: { Title: [...] } }
    private static string ReadError(string text, HttpStatusCode status)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            var parts = new List<string>();
            if (root.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String) parts.Add(e.GetString()!);
            if (root.TryGetProperty("errors", out var es) && es.ValueKind == JsonValueKind.Array)
                parts.AddRange(es.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!));
            if (root.TryGetProperty("fields", out var f) && f.ValueKind == JsonValueKind.Object)
                foreach (var field in f.EnumerateObject())
                    parts.AddRange(field.Value.EnumerateArray().Select(x => x.GetString() ?? ""));
            if (parts.Count > 0) return string.Join(" ", parts);
        }
        catch (JsonException) { /* not JSON */ }

        return status switch
        {
            HttpStatusCode.Forbidden => "You are not allowed to do this.",
            HttpStatusCode.NotFound => "Not found.",
            HttpStatusCode.Unauthorized => "Please log in again.",
            _ => "Something went wrong. Please try again."
        };
    }

    // The website's own login cookie holds who the user is + the API tokens (the cookie is HttpOnly and encrypted)
    private async Task SignInAsync(AuthResponse auth)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, auth.UserId.ToString()),
            new(ClaimTypes.Name, auth.FullName),
            new(ClaimTypes.Email, auth.Email),
            new(AccessTokenClaim, auth.AccessToken),
            new(RefreshTokenClaim, auth.RefreshToken),
            new(ExpiresAtClaim, auth.AccessTokenExpiresAt.ToUniversalTime().ToString("o"))
        };
        claims.AddRange(auth.Roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await _ctx.HttpContext!.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });
        _ctx.HttpContext.User = principal; // so the rest of this request already sees the new token
    }
}
