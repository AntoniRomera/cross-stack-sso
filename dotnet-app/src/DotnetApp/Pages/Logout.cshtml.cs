using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotnetApp.Pages;

public class LogoutModel : PageModel
{
    /// <summary>
    /// RP-initiated logout: clears the local cookie AND redirects to Keycloak's
    /// end-session endpoint (with id_token_hint + post_logout_redirect_uri).
    /// Because Keycloak's SSO session is shared, this also logs the user out of
    /// the Java app — single logout across both stacks.
    /// </summary>
    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToPage("/Index");
        }

        return SignOut(
            new AuthenticationProperties { RedirectUri = "/" },
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme);
    }
}
