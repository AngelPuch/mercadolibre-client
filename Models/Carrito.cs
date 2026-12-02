using System.Text.Json.Serialization;

namespace frontendnet.Models;

public class Carrito
{
    public List<CarritoItem> Items { get; set; } = [];

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal Subtotal { get; set; }
}
