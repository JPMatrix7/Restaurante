using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class ConfiguracaoReserva
{
    public int Id { get; set; }

    [Required]
    [Range(0, 43200, ErrorMessage = "Informe um valor entre 0 e 43200 minutos (até 30 dias)")]
    [Display(Name = "Antecedência mínima para reserva (minutos)")]
    public int AntecedenciaMinimaMinutos { get; set; } = 120;

    [Required]
    [Range(0, 1439)]
    [Display(Name = "Início do período de reservas (minutos desde 00:00)")]
    public int HorarioInicioMinutos { get; set; } = 1080; // 18:00

    [Required]
    [Range(1, 1440)]
    [Display(Name = "Fim do período de reservas (minutos desde 00:00)")]
    public int HorarioFimMinutos { get; set; } = 1320; // 22:00
}
