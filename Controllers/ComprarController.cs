using System.Net;
using frontendnet.Models;
using frontendnet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace frontendnet;

[Authorize(Roles = "Usuario")]
public class ComprarController(
    ProductosClientService productos,
    CarritoClientService carrito,
    IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index(string? s)
    {
        List<Producto>? lista = [];
        try
        {
            lista = await productos.GetAsync(s);
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");

            ViewData["ErrorMessage"] = "No se pudo conectar con el servidor. Inténtelo más tarde.";
        }

        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        ViewBag.search = s;
        return View(lista ?? []);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Agregar(CarritoItemInput input, string? s)
    {
        var search = string.IsNullOrWhiteSpace(s) ? null : s;

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.ContainsKey(nameof(CarritoItemInput.ProductoId)) &&
                ModelState[nameof(CarritoItemInput.ProductoId)]?.Errors.Count > 0
                ? "El producto no es válido."
                : "La cantidad debe ser un número entero entre 1 y 999.";
            return RedirectToAction(nameof(Index), new { s = search });
        }

        try
        {
            await carrito.PostItemAsync(input.ProductoId, input.Cantidad);
            TempData["MensajeExito"] = "Producto agregado al carrito.";
        }
        catch (ApiException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");

            TempData["ErrorMessage"] = ex.Mensaje;
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");

            TempData["ErrorMessage"] = "No se pudo conectar con el servidor. Inténtelo más tarde.";
        }

        return RedirectToAction(nameof(Index), new { s = search });
    }
}
