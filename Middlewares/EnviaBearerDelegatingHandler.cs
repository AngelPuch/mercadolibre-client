using System.Net.Http.Headers;
using System.Security.Claims;

namespace frontendnet.Middlewares;

public class EnviaBearerDelegatingHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var httpContext = httpContextAccessor.HttpContext;
        var jwt = httpContext?.Items["jwt"] as string ?? httpContext?.User.FindFirstValue("jwt");

        if (!string.IsNullOrWhiteSpace(jwt))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        }

        return base.SendAsync(request, cancellationToken);
    }
}