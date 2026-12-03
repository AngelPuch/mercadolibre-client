using System.Security.Claims;
using frontendnet.Services;

namespace frontendnet.Middlewares;

public class RefrescaTokenDelegatingHandler(AuthClientService auth, IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        var httpContext = httpContextAccessor.HttpContext;

        if (response.IsSuccessStatusCode &&
            response.Headers.Contains("Set-Authorization") &&
            httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            string? jwt = response.Headers.GetValues("Set-Authorization").FirstOrDefault();
            string? name = httpContext.User.FindFirstValue(ClaimTypes.Name);
            string? givenName = httpContext.User.FindFirstValue(ClaimTypes.GivenName);
            string? role = httpContext.User.FindFirstValue(ClaimTypes.Role);

            if (!string.IsNullOrWhiteSpace(jwt) &&
                !string.IsNullOrWhiteSpace(name) &&
                !string.IsNullOrWhiteSpace(givenName) &&
                !string.IsNullOrWhiteSpace(role))
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.Name, name),
                    new(ClaimTypes.GivenName, givenName),
                    new("jwt", jwt),
                    new(ClaimTypes.Role, role),
                };

                httpContext.Items["jwt"] = jwt;

                await auth.IniciaSesionAsync(claims);
            }
        }

        return response;
    }
}