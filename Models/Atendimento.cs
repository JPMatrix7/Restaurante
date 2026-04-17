using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public abstract class Atendimento
{
    public int Id { get; set; }

    public int PedidoId { get; set; }
    public Pedido? Pedido { get; set; }

    public abstract string DescricaoResumo { get; }

    public abstract decimal CalcularCobranca(decimal subtotal);
}

public class AtendimentoPresencial : Atendimento
{
    [Display(Name = "Mesa")]
    public int? MesaId { get; set; }
    public Mesa? Mesa { get; set; }

    public override string DescricaoResumo =>
        MesaId.HasValue ? $"Presencial — Mesa {Mesa?.Numero}" : "Presencial";

    public override decimal CalcularCobranca(decimal subtotal) => 0m;
}

public class AtendimentoDeliveryProprio : Atendimento
{
    [StringLength(300)]
    public string EnderecoEntrega { get; set; } = string.Empty;

    public decimal TaxaFixa { get; set; }

    public string? ModalidadeDescricao { get; set; }

    public override string DescricaoResumo =>
        $"Delivery próprio ({ModalidadeDescricao}) — R$ {TaxaFixa:F2}";

    public override decimal CalcularCobranca(decimal subtotal) => TaxaFixa;
}

public class AtendimentoDeliveryAplicativo : Atendimento
{
    [StringLength(300)]
    public string EnderecoEntrega { get; set; } = string.Empty;

    public int AplicativoParceiroId { get; set; }
    public AplicativoParceiro? AplicativoParceiro { get; set; }

    public decimal ComissaoPercentual { get; set; }

    public decimal TaxaFixa { get; set; }

    public override string DescricaoResumo =>
        $"Delivery via {AplicativoParceiro?.Nome} — R$ {TaxaFixa:F2} + {ComissaoPercentual:P0} comissão";

    public override decimal CalcularCobranca(decimal subtotal)
        => TaxaFixa + subtotal * ComissaoPercentual;
}
