using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Restaurante.Models.ViewModels;

public class CarrinhoViewModel
{
    public List<CarrinhoLinhaVM> Linhas { get; set; } = new();

    [Display(Name = "Tipo de pedido")]
    public TipoPedido Tipo { get; set; } = TipoPedido.Local;

    [Display(Name = "Endereço salvo")]
    public int? EnderecoClienteId { get; set; }

    [Display(Name = "Ou informe um novo endereço")]
    [StringLength(300)]
    public string? EnderecoManual { get; set; }

    [Display(Name = "Modalidade de delivery (próprio)")]
    public int? TaxaDeliveryId { get; set; }

    [Display(Name = "Aplicativo parceiro")]
    public int? AplicativoParceiroId { get; set; }

    public List<SelectListItem> Modalidades { get; set; } = new();
    public List<SelectListItem> Aplicativos { get; set; } = new();
    public List<SelectListItem> EnderecosDisponiveis { get; set; } = new();

    public decimal Subtotal => Linhas.Sum(l => l.Preco * l.Quantidade);
    public decimal Desconto => Linhas
        .Where(l => l.PratoDoDia)
        .Sum(l => l.Preco * l.Quantidade * Restaurante.Helpers.BusinessRules.DescontoPratoDoDia);
}

public class CarrinhoLinhaVM
{
    public int ItemId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public bool PratoDoDia { get; set; }
    public Turno Turno { get; set; }
    public int Quantidade { get; set; }
}

