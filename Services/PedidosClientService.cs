using frontendnet.Models;

namespace frontendnet.Services;

public class PedidosClientService(HttpClient client)
{
    public async Task<List<Pedido>?> GetAsync()
    {
        return await client.GetFromJsonAsync<List<Pedido>>("api/pedidos");
    }

    public async Task<Pedido?> ConfirmarAsync()
    {
        var response = await client.PostAsync("api/pedidos", null);
        await response.EnsureApiSuccessAsync();
        return await response.Content.ReadFromJsonAsync<Pedido>();
    }
}