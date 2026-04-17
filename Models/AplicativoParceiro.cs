using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restaurante.Models;

public class AplicativoParceiro
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Nome do aplicativo")]
    public string Nome { get; set; } = string.Empty;

    [Range(0, 1)]
    public decimal Comissao { get; set; }

    [NotMapped]
    [Range(0, 100, ErrorMessage = "Comissão entre 0 e 100%.")]
    [Display(Name = "Comissão (%)")]
    public decimal ComissaoPercentual
    {
        get => Math.Round(Comissao * 100m, 1);
        set => Comissao = Math.Round(value / 100m, 4);
    }

    [Range(0, 9999.99)]
    [Display(Name = "Taxa fixa")]
    public decimal TaxaFixa { get; set; }

    [Display(Name = "Ativo")]
    public bool Ativo { get; set; } = true;

    public ICollection<AtendimentoDeliveryAplicativo> Atendimentos { get; set; }
        = new List<AtendimentoDeliveryAplicativo>();
}
