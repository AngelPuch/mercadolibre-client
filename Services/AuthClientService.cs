using frontendnet.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace frontendnet.Services;

public class AuthClientService(HttpClient client, IHttpContextAccessor httpContextAccessor)
{
    public async Task<AuthUser?> ObtenTokenAsync(string email, string password)
    {
        Login usuario = new() { Email = email, Password = password };
        // Realizo la llamada al web API
        var response = await client.PostAsJsonAsync("api/auth", usuario);

        if (!response.IsSuccessStatusCode) return null;

        var token = await response.Content.ReadFromJsonAsync<AuthUser>();

        return token;
    }

    public async Task IniciaSesionAsync(List<Claim> claims)
    {
        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(claimsIdentity);
        var authProperties = new AuthenticationProperties();

        await httpContextAccessor.HttpContext!.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            authProperties);

        httpContextAccessor.HttpContext.User = principal;
    }

    public async Task RegistrarAsync(Registro model)
{
    var payload = new
    {
        nombre = model.Nombre,
        email = model.Email,
        password = model.Password
    };
    var response = await client.PostAsJsonAsync("api/registro", payload);
    await response.EnsureApiSuccessAsync();
}
}
