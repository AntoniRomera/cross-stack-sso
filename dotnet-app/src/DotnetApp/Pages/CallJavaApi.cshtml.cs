using DotnetApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotnetApp.Pages;

[Authorize]
public class CallJavaApiModel : PageModel
{
    private readonly JavaApiClient _javaApiClient;

    public CallJavaApiModel(JavaApiClient javaApiClient)
    {
        _javaApiClient = javaApiClient;
    }

    public JavaApiResult? Result { get; private set; }

    public void OnGet()
    {
    }

    public async Task OnPostAsync(CancellationToken cancellationToken)
    {
        Result = await _javaApiClient.GetProfileAsync(cancellationToken);
    }
}
