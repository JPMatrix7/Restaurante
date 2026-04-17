using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class ReservaMesa
{
    public int Id { get; set; }

    public int MesaId { get; set; }
    public Mesa? Mesa { get; set; }

    public string ClienteId { get; set; } = string.Empty;
    public ApplicationUser? Cliente { get; set; }

    [Required]
    [Display(Name = "Data e hora")]
    [DataType(DataType.DateTime)]
    public DateTime DataHora { get; set; }

    [Required]
    [Display(Name = "Quantidade de pessoas")]
    [Range(1, 50)]
    public int QuantidadePessoas { get; set; }

    public DateTime CriadaEm { get; set; } = DateTime.Now;

    public StatusReserva Status { get; set; } = StatusReserva.Pendente;

    [StringLength(300)]
    public string? ObservacaoGestor { get; set; }

    public DateTime DataReserva { get; set; }

    public Turno Turno { get; set; } = Turno.Jantar;

    [StringLength(12)]
    public string CodigoConfirmacao { get; set; } = string.Empty;
}
