namespace Restaurante.Models.ViewModels;

public class RelatoriosViewModel
{
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }
    public int TopN { get; set; }

    public List<FaturamentoPorTipoVM> FaturamentoPorTipo { get; set; } = new();
    public List<ItemMaisVendidoVM> ItensMaisVendidos { get; set; } = new();
    public List<ItemMaisVendidoVM> ItensMaisVendidosSugestao { get; set; } = new();
    public List<ItemMaisVendidoVM> ItensMaisVendidosSemSugestao { get; set; } = new();

    public decimal TotalGeral => FaturamentoPorTipo.Sum(f => f.Total);
    public int TotalPedidos => FaturamentoPorTipo.Sum(f => f.QuantidadePedidos);
}

public class FaturamentoPorTipoVM
{
    public string Tipo { get; set; } = string.Empty;
    public int QuantidadePedidos { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal TaxaEntrega { get; set; }
    public decimal Total { get; set; }

    public string Rotulo => Tipo switch
    {
        "Presencial" => "🍽️ Presencial",
        "DeliveryProprio" => "🛵 Delivery Próprio",
        "DeliveryAplicativo" => "📱 Delivery por Aplicativo",
        "SemClassificacao" => "❓ Sem classificação",
        _ => Tipo
    };
}

public class ItemMaisVendidoVM
{
    public string Nome { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal Faturamento { get; set; }
    public bool EraPratoDoDia { get; set; }
}
