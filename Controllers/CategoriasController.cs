using frontendnet.Models;
using frontendnet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace frontendnet;

[Authorize(Roles = "Administrador")]
public class CategoriasController(CategoriasClientService categorias) : Controller
{
    public async Task<IActionResult> Index()
    {
        List<Categoria>? lista = [];
        try
        {
            lista = await categorias.GetAsync();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");
        }
        return View(lista);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        Categoria? item = null;
        try
        {
            item = await categorias.GetAsync(id);
            if (item == null) return NotFound();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");
        }
        return View(item);
    }

    public IActionResult Crear()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CrearAsync(Categoria itemToCreate)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await categorias.PostAsync(itemToCreate);
                return RedirectToAction(nameof(Index));
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");

                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");

                ModelState.AddApiErrors(ex);
                return View(itemToCreate);
            }
            catch (HttpRequestException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");
                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");
            }
        }
        ModelState.AddModelError("Nombre", "No ha sido posible realizar la acción. Inténtelo nuevamente.");
        return View(itemToCreate);
    }

    public async Task<IActionResult> EditarAsync(int id)
    {
        try
        {
            Categoria? itemToEdit = await categorias.GetAsync(id);
            if (itemToEdit == null) return NotFound();
            return View(itemToEdit);
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");
        }
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> EditarAsync(int id, Categoria itemToEdit)
    {
        if (id != itemToEdit.CategoriaId) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                await categorias.PutAsync(itemToEdit);
                return RedirectToAction(nameof(Index));
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");

                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");

                ModelState.AddApiErrors(ex);
                return View(itemToEdit);
            }
            catch (HttpRequestException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");
                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");
            }
        }
        ModelState.AddModelError("Nombre", "No ha sido posible realizar la acción. Inténtelo nuevamente.");
        return View(itemToEdit);
    }

    public async Task<IActionResult> Eliminar(int id, bool? showError = false)
    {
        Categoria? itemToDelete = null;
        try
        {
            itemToDelete = await categorias.GetAsync(id);
            if (itemToDelete == null) return NotFound();

            if (showError.GetValueOrDefault())
                ViewData["ErrorMessage"] = TempData["ErrorMessage"] ?? "No ha sido posible realizar la acción. Inténtelo nuevamente.";
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");
        }

        return View(itemToDelete);
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar(int id)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await categorias.DeleteAsync(id);
                return RedirectToAction(nameof(Index));
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");

                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");

                TempData["ErrorMessage"] = ex.Mensaje;
            }
            catch (HttpRequestException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");
                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");
            }
        }
        return RedirectToAction(nameof(Eliminar), new { id, showError = true });
    }
}
