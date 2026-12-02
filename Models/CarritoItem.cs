using System.Text.Json.Serialization;

namespace frontendnet.Models;

public class CarritoItem
{
    public int ProductoId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public int? ArchivoId { get; set; }
    public int Cantidad { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal PrecioUnitario { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal Subtotal { get; set; }
}
