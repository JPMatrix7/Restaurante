using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class Pedido
{
    public int Id { get; set; }

    public string ClienteId { get; set; } = string.Empty;
    public ApplicationUser? Cliente { get; set; }

    [Display(Name = "Tipo")]
    public TipoPedido Tipo { get; set; }

    [Display(Name = "Turno")]
    public Turno Turno { get; set; }

    public DateTime CriadoEm { get; set; } = DateTime.Now;

    [Display(Name = "Endereço de entrega")]
    public string? EnderecoEntrega { get; set; }

    [Display(Name = "Modalidade de delivery")]
    public string? ModalidadeDelivery { get; set; }

    [Display(Name = "Taxa de entrega")]
    public decimal TaxaEntrega { get; set; }

    [Display(Name = "Subtotal")]
    public decimal Subtotal { get; set; }

    [Display(Name = "Desconto")]
    public decimal Desconto { get; set; }

    [Display(Name = "Total")]
    public decimal Total { get; set; }

    public StatusPedido Status { get; set; } = StatusPedido.Pendente;

    public ICollection<ItemPedido> Itens { get; set; } = new List<ItemPedido>();

    public Atendimento? Atendimento { get; set; }
}

public class ItemPedido
{
    public int Id { get; set; }

    public int PedidoId { get; set; }
    public Pedido? Pedido { get; set; }

    public int ItemCardapioId { get; set; }
    public ItemCardapio? ItemCardapio { get; set; }

    public int Quantidade { get; set; }

    public decimal PrecoUnitario { get; set; }

    public bool EraPratoDoDia { get; set; }
}
