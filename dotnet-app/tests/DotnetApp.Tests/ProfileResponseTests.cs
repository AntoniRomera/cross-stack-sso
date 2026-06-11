using DotnetApp.Services;
using Xunit;

namespace DotnetApp.Tests;

/// <summary>
/// Unit tests for the cross-stack contract: parsing the JSON the Java resource
/// server returns from <c>GET /api/profile</c>. These run unmocked against the
/// real <see cref="ProfileResponse.FromJson"/> deserializer.
/// </summary>
public class ProfileResponseTests
{
    [Fact]
    public void FromJson_ParsesFullPayload_FromJavaResourceServer()
    {
        // Shape mirrors com.portfolio.javaapp.web.ProfileResponse.
        const string json = """
        {
          "subject": "a1b2c3",
          "username": "demo",
          "email": "demo@example.com",
          "issuer": "http://localhost:8080/realms/portfolio",
          "roles": ["user", "viewer"],
          "scopes": ["openid", "profile", "email"]
        }
        """;

        var profile = ProfileResponse.FromJson(json);

        Assert.NotNull(profile);
        Assert.Equal("a1b2c3", profile!.Subject);
        Assert.Equal("demo", profile.Username);
        Assert.Equal("demo@example.com", profile.Email);
        Assert.Equal("http://localhost:8080/realms/portfolio", profile.Issuer);
        Assert.Equal(new[] { "user", "viewer" }, profile.Roles);
        Assert.Equal(new[] { "openid", "profile", "email" }, profile.Scopes);
    }

    [Fact]
    public void FromJson_DefaultsCollectionsToEmpty_WhenOmitted()
    {
        const string json = """{ "subject": "x", "username": "y" }""";

        var profile = ProfileResponse.FromJson(json);

        Assert.NotNull(profile);
        Assert.Empty(profile!.Roles);
        Assert.Empty(profile.Scopes);
        Assert.Null(profile.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not valid json")]
    public void FromJson_ReturnsNull_ForNullBlankOrInvalid(string? json)
    {
        Assert.Null(ProfileResponse.FromJson(json));
    }

    [Fact]
    public void Summarize_RendersRoles()
    {
        var profile = ProfileResponse.FromJson(
            """{ "subject": "s1", "username": "demo", "roles": ["user", "admin"] }""");

        Assert.NotNull(profile);
        Assert.Equal("demo (s1) — roles: user, admin", profile!.Summarize());
    }

    [Fact]
    public void Summarize_RendersNone_WhenNoRoles()
    {
        var profile = ProfileResponse.FromJson("""{ "subject": "s1", "username": "demo" }""");

        Assert.NotNull(profile);
        Assert.Equal("demo (s1) — roles: none", profile!.Summarize());
    }
}
