using System.Net;
using frontendnet.Models;
using frontendnet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace frontendnet;

[Authorize(Roles = "Usuario")]
public class CarritoController(CarritoClientService carrito, IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index()
    {
        Carrito modelo = new();
        try
        {
            modelo = await carrito.GetAsync();
        }
        catch (ApiException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");

            ViewData["ErrorMessage"] = ex.Mensaje;
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");

            ViewData["ErrorMessage"] = "No se pudo conectar con el servidor. Inténtelo más tarde.";
        }

        ViewBag.Url = configuration["UrlWebAPI"];
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Actualizar(CarritoItemInput input)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.ContainsKey(nameof(CarritoItemInput.ProductoId)) &&
                ModelState[nameof(CarritoItemInput.ProductoId)]?.Errors.Count > 0
                ? "El producto no es válido."
                : "La cantidad debe ser un número entero entre 1 y 999.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await carrito.PutItemAsync(input.ProductoId, input.Cantidad);
            TempData["MensajeExito"] = "Cantidad actualizada correctamente.";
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

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int productoId)
    {
        if (!ModelState.IsValid || productoId < 1)
        {
            TempData["ErrorMessage"] = "El producto no es válido.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await carrito.DeleteItemAsync(productoId);
            TempData["MensajeExito"] = "Producto eliminado del carrito.";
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

        return RedirectToAction(nameof(Index));
    }
}
