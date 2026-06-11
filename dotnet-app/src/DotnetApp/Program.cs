using System.IdentityModel.Tokens.Jwt;
using DotnetApp.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
// (Microsoft.IdentityModel.Protocols.OpenIdConnect provides OpenIdConnectResponseType.)

var builder = WebApplication.CreateBuilder(args);

// Keep the original claim type names (e.g. "preferred_username", "roles")
// instead of the long SOAP-style URIs ASP.NET maps them to by default.
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

// ---------------------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------------------
// Issuer = browser-facing URL that signs the tokens (the `iss` we validate).
// InternalBase = container-facing base for back-channel discovery/token/JWKS.
// This split is the crux of making SSO work across the Docker host boundary.
var kc = builder.Configuration.GetSection("Keycloak");
var issuer = kc["Issuer"] ?? "http://localhost:8080/realms/portfolio";
var internalBase = kc["InternalBase"] ?? "http://keycloak:8080";
var realm = kc["Realm"] ?? "portfolio";
var clientId = kc["ClientId"] ?? "dotnet-app";
var clientSecret = kc["ClientSecret"]
    ?? throw new InvalidOperationException("Keycloak:ClientSecret is not configured.");

var internalAuthority = $"{internalBase.TrimEnd('/')}/realms/{realm}";
var javaApiBaseUrl = builder.Configuration["JavaApi:BaseUrl"] ?? "http://java-app:8080";

// ---------------------------------------------------------------------------
// Authentication: cookie session + OIDC challenge against Keycloak
// ---------------------------------------------------------------------------
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
        options.DefaultSignOutScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        // Authority is the *validated* issuer (browser URL). But the metadata
        // document lives behind the container hostname, so we fetch it from the
        // internal address and disable HTTPS for the local demo.
        options.Authority = issuer;
        options.MetadataAddress = $"{internalAuthority}/.well-known/openid-configuration";
        options.RequireHttpsMetadata = false;

        options.ClientId = clientId;
        options.ClientSecret = clientSecret;
        options.ResponseType = OpenIdConnectResponseType.Code;

        // Persist access_token / id_token / refresh_token in the auth cookie so
        // we can forward the access token to the Java resource server later.
        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = true;

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
        options.Scope.Add("roles");

        // Callback paths (must match redirect URIs in realm-export.json).
        options.CallbackPath = "/signin-oidc";
        options.SignedOutCallbackPath = "/signout-callback-oidc";
        options.SignedOutRedirectUri = "/";

        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            NameClaimType = "preferred_username",
            RoleClaimType = "roles",
            // We fetch metadata from the internal address but the tokens are
            // signed with the browser-facing issuer; validate against that.
            ValidIssuer = issuer
        };

        // Because Keycloak runs with KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true, the
        // discovery document we fetch from http://keycloak:8080 reports its
        // token/authorization/JWKS endpoints under that same internal host
        // (back-channel), while the `issuer` field stays the pinned browser URL
        // http://localhost:8080/realms/portfolio. So back-channel token/JWKS
        // calls stay inside the compose network automatically, and we only need
        // to pin ValidIssuer (above) for token validation. No manual endpoint
        // rewriting required.
        options.Events = new OpenIdConnectEvents
        {
            OnRedirectToIdentityProviderForSignOut = context =>
            {
                // Ensure RP-initiated logout returns the browser to the app.
                context.ProtocolMessage.PostLogoutRedirectUri =
                    $"{context.Request.Scheme}://{context.Request.Host}/signout-callback-oidc";
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ---------------------------------------------------------------------------
// Typed HttpClient for calling the Java resource server with the access token
// ---------------------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<JavaApiClient>(client =>
{
    client.BaseAddress = new Uri(javaApiBaseUrl);
});

builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

// Liveness endpoint for the Docker healthcheck (public).
app.MapGet("/healthz", () => Results.Ok("healthy")).AllowAnonymous();

app.Run();

// Exposed so the WebApplicationFactory integration test can reference the entry point.
public partial class Program { }
