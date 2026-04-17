using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models.ViewModels;

public class ConfiguracaoReservaViewModel
{
    public int Id { get; set; }

    [Range(0, 720, ErrorMessage = "Entre 0 e 720 horas.")]
    [Display(Name = "Antecedência (horas)")]
    public int AntecedenciaHoras { get; set; }

    [Range(0, 59, ErrorMessage = "Entre 0 e 59 minutos.")]
    [Display(Name = "Antecedência (minutos)")]
    public int AntecedenciaMinutos { get; set; }

    [Required(ErrorMessage = "Informe o horário de início.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Horário inválido (use HH:mm).")]
    [Display(Name = "Início")]
    public string HorarioInicio { get; set; } = "18:00";

    [Required(ErrorMessage = "Informe o horário de fim.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Horário inválido (use HH:mm).")]
    [Display(Name = "Fim")]
    public string HorarioFim { get; set; } = "22:00";

    public int AntecedenciaTotalMinutos => AntecedenciaHoras * 60 + AntecedenciaMinutos;

    public static ConfiguracaoReservaViewModel FromEntity(ConfiguracaoReserva cfg) => new()
    {
        Id = cfg.Id,
        AntecedenciaHoras = cfg.AntecedenciaMinimaMinutos / 60,
        AntecedenciaMinutos = cfg.AntecedenciaMinimaMinutos % 60,
        HorarioInicio = FormatMinutos(cfg.HorarioInicioMinutos),
        HorarioFim = FormatMinutos(cfg.HorarioFimMinutos)
    };

    public static string FormatMinutos(int minutos)
    {
        if (minutos >= 1440) return "24:00";
        return $"{minutos / 60:D2}:{minutos % 60:D2}";
    }

    public static int ParseMinutos(string hhmm)
    {
        if (hhmm == "24:00") return 1440;
        var parts = hhmm.Split(':');
        return int.Parse(parts[0]) * 60 + int.Parse(parts[1]);
    }
}
