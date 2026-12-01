using System.Text.Json.Serialization;

namespace frontendnet.Models;

public class PedidoItem
{
    public int? ProductoId { get; set; }
    public string? Titulo { get; set; }
    public int Cantidad { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal PrecioUnitario { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal Subtotal { get; set; }
}