using System.ComponentModel.DataAnnotations;

namespace frontendnet.Models;

public class CarritoItemInput
{
    [Required(ErrorMessage = "El producto es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El producto no es válido.")]
    public int ProductoId { get; set; }

    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(1, 999, ErrorMessage = "La cantidad debe ser un número entero entre 1 y 999.")]
    public int Cantidad { get; set; } = 1;
}
