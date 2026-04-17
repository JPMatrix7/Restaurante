using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class SugestaoChefe
{
    public int Id { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Data")]
    public DateTime Data { get; set; } = DateTime.Today;

    [Required]
    [Display(Name = "Turno")]
    public Turno Turno { get; set; }

    [Required]
    [Display(Name = "Item do cardápio")]
    public int ItemCardapioId { get; set; }
    public ItemCardapio? ItemCardapio { get; set; }

    public DateTime CriadaEm { get; set; } = DateTime.Now;
}
