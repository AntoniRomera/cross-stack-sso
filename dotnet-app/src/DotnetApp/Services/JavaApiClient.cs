using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;

namespace DotnetApp.Services;

/// <summary>
/// Typed <see cref="HttpClient"/> that calls the Java OAuth2 resource server's
/// <c>/api/profile</c> endpoint, forwarding the current user's Keycloak
/// access token as a Bearer credential. This is the cross-stack trust proof:
/// the .NET app passes the token it received from Keycloak straight to the Java
/// app, which validates the very same JWT.
/// </summary>
public sealed class JavaApiClient
{
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<JavaApiClient> _logger;

    public JavaApiClient(
        HttpClient http,
        IHttpContextAccessor httpContextAccessor,
        ILogger<JavaApiClient> logger)
    {
        _http = http;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    /// <summary>
    /// Calls <c>GET /api/profile</c> on the Java app with the signed-in user's
    /// access token and returns the parsed response.
    /// </summary>
    public async Task<JavaApiResult> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("No active HttpContext.");

        // SaveTokens=true persisted the access token in the auth cookie.
        var accessToken = await httpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(accessToken))
        {
            return JavaApiResult.Failure("No access token found on the current session. Please log in again.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Java API returned {StatusCode}: {Body}", (int)response.StatusCode, body);
                return JavaApiResult.Failure(
                    $"Java API responded {(int)response.StatusCode} {response.ReasonPhrase}.", body);
            }

            var profile = ProfileResponse.FromJson(body);
            if (profile is null)
            {
                return JavaApiResult.Failure("Java API returned a body that could not be parsed.", body);
            }

            return JavaApiResult.Success(profile, body);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to reach the Java API.");
            return JavaApiResult.Failure($"Could not reach the Java API: {ex.Message}");
        }
    }
}

/// <summary>Outcome of a call to the Java resource server.</summary>
public sealed record JavaApiResult(bool Ok, ProfileResponse? Profile, string? RawBody, string? Error)
{
    public static JavaApiResult Success(ProfileResponse profile, string rawBody) =>
        new(true, profile, rawBody, null);

    public static JavaApiResult Failure(string error, string? rawBody = null) =>
        new(false, null, rawBody, error);
}
