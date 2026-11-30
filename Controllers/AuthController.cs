using System.Net;
using System.Security.Claims;
using frontendnet.Models;
using frontendnet.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace frontendnet;

public class AuthController(AuthClientService auth) : Controller
{
    [AllowAnonymous]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IndexAsync(Login model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                // Esta función verifica en backend que el correo y contraseña sean válidos
                var token = await auth.ObtenTokenAsync(model.Email, model.Password);

                if (token == null)
                {
                    ModelState.AddModelError("Email", "Credenciales no válidas. Inténtelo nuevamente.");
                    return View(model);
                }
                
                var claims = new List<Claim>
                {
                    // Todo esto se guarda en la Cookie
                    new(ClaimTypes.Name, token!.Email),
                    new(ClaimTypes.GivenName, token.Nombre),
                    new("jwt", token.Jwt),
                    new(ClaimTypes.Role, token.Rol),
                };

                await auth.IniciaSesionAsync(claims);
                // Usuario válido
                if (token.Rol == "Administrador")
                    return RedirectToAction("Index", "Productos");
                else
                    return RedirectToAction("Index", "Home");
            }
            catch (Exception)
            {
                ModelState.AddModelError("Email", "Credenciales no válidas. Inténtelo nuevamente.");
            }
        }
        return View(model);
    }

    [Authorize]
    public async Task<IActionResult> SalirAsync()
    {
        // Cierra la sesión
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        // Sino, se redirige a la página inicial
        return RedirectToAction("Index", "Auth");
    }

    [AllowAnonymous] public IActionResult Registro() => View();

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken] 
    public async Task<IActionResult> RegistroAsync(Registro model)
    {
        if (ModelState.IsValid)
        {
            try 
            {
                await auth.RegistrarAsync(model); TempData["MensajeExito"] = "Cuenta creada correctamente. Ya puedes iniciar sesión."; return RedirectToAction(nameof(Index)); 
            }
            catch (ApiException ex)
            {
                if(ex.StatusCode == HttpStatusCode.Conflict)
                {
                    ModelState.AddApiErrors(ex, "Email");
                }
                else
                {
                    ModelState.AddApiErrors(ex);
                }
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError("", "No se pudo conectar con el servidor. Inténtelo más tarde.");
            }
        }
        return View(model);
    }
}
