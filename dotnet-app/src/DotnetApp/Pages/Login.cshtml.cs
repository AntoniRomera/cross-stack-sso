using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotnetApp.Pages;

public class LoginModel : PageModel
{
    /// <summary>
    /// Issues an OIDC challenge that redirects the browser to Keycloak. After a
    /// successful login the user is returned to <paramref name="returnUrl"/>.
    /// </summary>
    public IActionResult OnGet(string? returnUrl = null)
    {
        // Only honor local return URLs to avoid open-redirects.
        var target = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/";

        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(target);
        }

        return Challenge(
            new AuthenticationProperties { RedirectUri = target },
            OpenIdConnectDefaults.AuthenticationScheme);
    }
}
