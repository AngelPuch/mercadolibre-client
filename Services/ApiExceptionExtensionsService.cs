using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace frontendnet.Services;

public record ApiFieldErrorService(string? Path, string Msg);

public class ApiException : HttpRequestException
{
    public string Mensaje { get; }
    public List<ApiFieldErrorService> Errores { get; }

    public ApiException(HttpStatusCode statusCode, string mensaje, List<ApiFieldErrorService>? errores = null)
        : base(mensaje, null, statusCode)
    {
        Mensaje = mensaje;
        Errores = errores ?? [];
    }
}

public static class ApiExceptionExtensionsService
{
    public static async Task EnsureApiSuccessAsync(this HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        string mensaje = $"Error {(int)response.StatusCode} ({response.ReasonPhrase})";
        var errores = new List<ApiFieldErrorService>();

        var content = await response.Content.ReadAsStringAsync();

        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("mensaje", out var mensajeProp) && mensajeProp.ValueKind == JsonValueKind.String)
                    {
                        mensaje = mensajeProp.GetString() ?? mensaje;
                    }
                    else if (root.TryGetProperty("message", out var messageProp) && messageProp.ValueKind == JsonValueKind.String)
                    {
                        mensaje = messageProp.GetString() ?? mensaje;
                    }

                    if (root.TryGetProperty("errores", out var erroresProp) && erroresProp.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in erroresProp.EnumerateArray())
                        {
                            if (item.ValueKind != JsonValueKind.Object)
                                continue;

                            string? path = item.TryGetProperty("path", out var pathProp) && pathProp.ValueKind == JsonValueKind.String
                                ? pathProp.GetString()
                                : null;

                            string? msg = item.TryGetProperty("msg", out var msgProp) && msgProp.ValueKind == JsonValueKind.String
                                ? msgProp.GetString()
                                : null;

                            if (!string.IsNullOrWhiteSpace(msg))
                            {
                                errores.Add(new ApiFieldErrorService(path, msg));
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
            }
        }

        throw new ApiException(response.StatusCode, mensaje, errores);
    }

    public static void AddApiErrors(this ModelStateDictionary modelState, ApiException ex, string defaultKey = "")
    {
        if (ex.Errores.Count > 0)
        {
            foreach (var error in ex.Errores)
            {
                var key = string.IsNullOrWhiteSpace(error.Path)
                    ? defaultKey
                    : char.ToUpper(error.Path[0]) + error.Path[1..];

                modelState.AddModelError(key, error.Msg);
            }
        }
        else
        {
            modelState.AddModelError(defaultKey, ex.Mensaje);
        }
    }
}