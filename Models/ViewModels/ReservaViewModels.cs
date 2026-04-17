using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models.ViewModels;

public class ReservaFormViewModel
{
    [Required(ErrorMessage = "Informe a quantidade de pessoas")]
    [Range(1, 50, ErrorMessage = "Quantidade entre 1 e 50")]
    [Display(Name = "Quantidade de pessoas")]
    public int QuantidadePessoas { get; set; }

    [Required(ErrorMessage = "Informe a data e hora")]
    [Display(Name = "Data e hora")]
    [DataType(DataType.DateTime)]
    public DateTime DataHora { get; set; }

    public List<Mesa> MesasDisponiveis { get; set; } = new();
}
