using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class Mesa
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Número da mesa")]
    [Range(1, 9999)]
    public int Numero { get; set; }

    [Required]
    [Display(Name = "Capacidade (pessoas)")]
    [Range(1, 50, ErrorMessage = "Capacidade deve ser entre 1 e 50")]
    public int Capacidade { get; set; }

    [Display(Name = "Ativa")]
    public bool Ativa { get; set; } = true;

    public ICollection<ReservaMesa> Reservas { get; set; } = new List<ReservaMesa>();
}
