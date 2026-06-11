using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotnetApp.Pages;

[Authorize]
public class ClaimsModel : PageModel
{
    public IReadOnlyList<Claim> Claims { get; private set; } = Array.Empty<Claim>();

    public void OnGet()
    {
        Claims = User.Claims
            .OrderBy(c => c.Type, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
