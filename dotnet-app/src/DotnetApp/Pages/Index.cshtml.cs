using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotnetApp.Pages;

public class IndexModel : PageModel
{
    public bool IsAuthenticated => User.Identity?.IsAuthenticated ?? false;

    public string DisplayName => User.Identity?.Name ?? "unknown";

    public void OnGet()
    {
    }
}
