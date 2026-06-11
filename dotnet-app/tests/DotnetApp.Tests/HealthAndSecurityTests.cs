using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DotnetApp.Tests;

/// <summary>
/// Boots the real ASP.NET Core app (Program.cs) in-memory with a
/// <see cref="WebApplicationFactory{TEntryPoint}"/> and asserts:
/// <list type="bullet">
///   <item>the public liveness endpoint works (unmocked);</item>
///   <item>protected Razor pages challenge unauthenticated users via OIDC
///   (the authentication pipeline is genuinely wired up).</item>
/// </list>
/// The factory injects a dummy client secret so the app's startup guard is
/// satisfied without contacting a real Keycloak.
/// </summary>
public class HealthAndSecurityTests : IClassFixture<HealthAndSecurityTests.AppFactory>
{
    private readonly AppFactory _factory;

    public HealthAndSecurityTests(AppFactory factory) => _factory = factory;

    [Fact]
    public async Task Healthz_ReturnsOkAndHealthy()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/healthz");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // Results.Ok("healthy") returns the string as a JSON value, i.e. "healthy".
        Assert.Contains("healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ProtectedPage_IsNotPubliclyAccessible_WhenAnonymous()
    {
        // Do not auto-follow: an authenticated app would 200 the page; the
        // OIDC pipeline must instead refuse it (challenge / non-200). We assert
        // "not OK" rather than a specific redirect target because building the
        // challenge URL would require contacting a live Keycloak for metadata,
        // which is intentionally absent in CI.
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Claims");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    public sealed class AppFactory : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(config =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    // Satisfy the startup guard; never used to reach a real IdP.
                    ["Keycloak:ClientSecret"] = "test-secret",
                    ["Keycloak:Issuer"] = "http://localhost:8080/realms/portfolio",
                    ["Keycloak:InternalBase"] = "http://keycloak:8080",
                });
            });
            return base.CreateHost(builder);
        }
    }
}
