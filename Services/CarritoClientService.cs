using frontendnet.Models;

namespace frontendnet.Services;

public class CarritoClientService(HttpClient client)
{
    public async Task<Carrito> GetAsync()
    {
        var response = await client.GetAsync("api/carrito");
        await response.EnsureApiSuccessAsync();
        return await response.Content.ReadFromJsonAsync<Carrito>() ?? new Carrito();
    }

    public async Task PostItemAsync(int productoId, int cantidad)
    {
        var payload = new { productoId, cantidad };
        var response = await client.PostAsJsonAsync("api/carrito/items", payload);
        await response.EnsureApiSuccessAsync();
    }

    public async Task PutItemAsync(int productoId, int cantidad)
    {
        var payload = new { cantidad };
        var response = await client.PutAsJsonAsync($"api/carrito/items/{productoId}", payload);
        await response.EnsureApiSuccessAsync();
    }

    public async Task DeleteItemAsync(int productoId)
    {
        var response = await client.DeleteAsync($"api/carrito/items/{productoId}");
        await response.EnsureApiSuccessAsync();
    }
}
