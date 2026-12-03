using frontendnet.Models;
using frontendnet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace frontendnet;

[Authorize(Roles = "Administrador")]
public class ArchivosController(ArchivosClientService archivos, IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index()
    {
        List<Archivo>? lista = [];
        try
        {
            lista = await archivos.GetAsync();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");
        }
        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        return View(lista);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        Archivo? item = null;
        try
        {
            item = await archivos.GetAsync(id);
            if (item == null) return NotFound();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return RedirectToAction("Salir", "Auth");
            if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return RedirectToAction("AccessDenied", "Home");
        }
        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        return View(item);
    }

    public IActionResult Crear()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CrearAsync(Upload itemToCreate)
    {
        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        if (ModelState.IsValid)
        {
            try
            {
                const long maxFileSize = 2 * 1024 * 1024;
                if (itemToCreate.Portada.Length > maxFileSize)
                {
                    ModelState.AddModelError("Portada", $"{itemToCreate.Portada.Length / 1024} KB supera el tamaño máximo permitido (2 MB).");
                    return View(itemToCreate);
                }
                if (itemToCreate.Portada.ContentType != "image/jpeg")
                {
                    ModelState.AddModelError("Portada", $"{itemToCreate.Portada.FileName} no tiene una extensión permitida.");
                    return View(itemToCreate);
                }

                await archivos.PostAsync(itemToCreate);
                return RedirectToAction(nameof(Index));
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");

                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");

                ModelState.AddApiErrors(ex, "Portada");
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
        ModelState.AddModelError("Portada", "No ha sido posible realizar la acción. Inténtelo nuevamente.");
        return View(itemToCreate);
    }

    public async Task<IActionResult> EditarAsync(int id)
    {
        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        try
        {
            Archivo? itemToEdit = await archivos.GetAsync(id);
            ViewBag.ArchivoId = itemToEdit?.ArchivoId;
            ViewBag.Nombre = itemToEdit?.Nombre;
            if (itemToEdit == null) return NotFound();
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
    public async Task<IActionResult> EditarAsync(int id, Upload itemToEdit)
    {
        if (itemToEdit == null) return NotFound();
        if (id != itemToEdit.ArchivoId) return NotFound();

        ViewBag.ArchivoId = itemToEdit.ArchivoId;
        ViewBag.Nombre = itemToEdit.Nombre;
        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        if (ModelState.IsValid)
        {
            try
            {
                const long maxFileSize = 2 * 1024 * 1024;
                if (itemToEdit.Portada.Length > maxFileSize)
                {
                    ModelState.AddModelError("Portada", $"{itemToEdit.Portada.Length / 1024} KB supera el tamaño máximo permitido (2 MB).");
                    return View(itemToEdit);
                }
                if (itemToEdit.Portada.ContentType != "image/jpeg")
                {
                    ModelState.AddModelError("Portada", $"{itemToEdit.Portada.FileName} no tiene una extensión permitida.");
                    return View(itemToEdit);
                }

                await archivos.PutAsync(itemToEdit);
                return RedirectToAction(nameof(Index));
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToAction("Salir", "Auth");

                if (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    return RedirectToAction("AccessDenied", "Home");

                ModelState.AddApiErrors(ex, "Portada");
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
        ModelState.AddModelError("Portada", "No ha sido posible realizar la acción. Inténtelo nuevamente.");
        return View(itemToEdit);
    }

    public async Task<IActionResult> Eliminar(int id, bool? showError = false)
    {
        Archivo? itemToDelete = null;
        try
        {
            itemToDelete = await archivos.GetAsync(id);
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
        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        return View(itemToDelete);
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar(int id)
    {
        ViewBag.Url = configuration["UrlWebAPIPublica"] ?? configuration["UrlWebAPI"];
        if (ModelState.IsValid)
        {
            try
            {
                await archivos.DeleteAsync(id);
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
