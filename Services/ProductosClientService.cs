using frontendnet.Models;

namespace frontendnet.Services;

public class ProductosClientService(HttpClient client)
{
    public async Task<List<Producto>?> GetAsync(string? search)
    {
        return await client.GetFromJsonAsync<List<Producto>>($"api/productos?s={search}");
    }

    public async Task<Producto?> GetAsync(int id)
    {
        return await client.GetFromJsonAsync<Producto>($"api/productos/{id}");
    }

    public async Task PostAsync(Producto producto)
    {
        var response = await client.PostAsJsonAsync("api/productos", producto);
        await response.EnsureApiSuccessAsync();
    }

    public async Task PutAsync(Producto producto)
    {
        var response = await client.PutAsJsonAsync($"api/productos/{producto.ProductoId}", producto);
        await response.EnsureApiSuccessAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var response = await client.DeleteAsync($"api/productos/{id}");
        await response.EnsureApiSuccessAsync();
    }

    public async Task PostAsync(int id, int categoriaid)
    {
        var response = await client.PostAsJsonAsync($"api/productos/{id}/categoria", new { categoriaid });
        await response.EnsureApiSuccessAsync();
    }

    public async Task DeleteAsync(int id, int categoriaid)
    {
        var response = await client.DeleteAsync($"api/productos/{id}/categoria/{categoriaid}");
        await response.EnsureApiSuccessAsync();
    }
}
