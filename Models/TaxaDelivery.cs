using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class TaxaDelivery
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    [Display(Name = "Modalidade")]
    public string Modalidade { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Turno")]
    public Turno Turno { get; set; }

    [Required]
    [Range(0, 999.99)]
    [Display(Name = "Valor da taxa (R$)")]
    public decimal Valor { get; set; }

    [Display(Name = "Ativa")]
    public bool Ativa { get; set; } = true;
}
