using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotnetApp.Services;

/// <summary>
/// Strongly-typed representation of the JSON returned by the Java resource
/// server's <c>GET /api/profile</c> endpoint.
/// </summary>
public sealed class ProfileResponse
{
    [JsonPropertyName("subject")]
    public string Subject { get; init; } = string.Empty;

    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("issuer")]
    public string? Issuer { get; init; }

    [JsonPropertyName("roles")]
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    [JsonPropertyName("scopes")]
    public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Parses the raw JSON body from the Java API into a <see cref="ProfileResponse"/>.
    /// Returns <c>null</c> for null/blank/invalid input rather than throwing, so
    /// callers can render a friendly error. This helper is unit-tested.
    /// </summary>
    public static ProfileResponse? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ProfileResponse>(json, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// A short, human-readable one-line summary used in the UI.
    /// </summary>
    public string Summarize() =>
        $"{Username} ({Subject}) — roles: {(Roles.Count == 0 ? "none" : string.Join(", ", Roles))}";
}
