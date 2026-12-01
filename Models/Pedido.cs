using System.Text.Json.Serialization;

namespace frontendnet.Models;

public class Pedido
{
    public int PedidoId { get; set; }
    public DateTime Fecha { get; set; }
    public string Estado { get; set; } = string.Empty;

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] 
    public decimal Total { get; set; }
    public PedidoUsuario? Usuario { get; set; }
    public List<PedidoItem> Items { get; set; } = [];
}