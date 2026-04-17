using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;
using Restaurante.Models.ViewModels;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class RelatoriosController : Controller
{
    private readonly ApplicationDbContext _db;
    public RelatoriosController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index(DateTime? inicio = null, DateTime? fim = null, int top = 10)
    {
        // Período padrão: últimos 30 dias
        var dataInicio = (inicio ?? DateTime.Today.AddDays(-30)).Date;
        var dataFim = (fim ?? DateTime.Today).Date.AddDays(1); // inclui o dia inteiro
        if (top < 1) top = 10;
        if (top > 100) top = 100;

        var pedidosNoPeriodo = _db.Pedidos
            .Where(p => p.CriadoEm >= dataInicio
                        && p.CriadoEm < dataFim
                        && p.Status != StatusPedido.Cancelado);

        // ---------- 1) Faturamento por tipo de atendimento ----------
        // Usa a hierarquia polimórfica (TPH) via EF.Property para pegar o discriminador
        var atendimentoPorTipo = await _db.Atendimentos
            .Include(a => a.Pedido)
            .Where(a => a.Pedido!.CriadoEm >= dataInicio
                        && a.Pedido.CriadoEm < dataFim
                        && a.Pedido.Status != StatusPedido.Cancelado)
            .GroupBy(a => EF.Property<string>(a, "TipoAtendimento"))
            .Select(g => new FaturamentoPorTipoVM
            {
                Tipo = g.Key,
                QuantidadePedidos = g.Count(),
                Subtotal = g.Sum(a => a.Pedido!.Subtotal),
                Desconto = g.Sum(a => a.Pedido!.Desconto),
                TaxaEntrega = g.Sum(a => a.Pedido!.TaxaEntrega),
                Total = g.Sum(a => a.Pedido!.Total)
            })
            .ToListAsync();

        // Pedidos legados (sem Atendimento) — exibidos como "Sem classificação"
        var legados = await pedidosNoPeriodo
            .Where(p => p.Atendimento == null)
            .GroupBy(p => 1)
            .Select(g => new FaturamentoPorTipoVM
            {
                Tipo = "SemClassificacao",
                QuantidadePedidos = g.Count(),
                Subtotal = g.Sum(p => p.Subtotal),
                Desconto = g.Sum(p => p.Desconto),
                TaxaEntrega = g.Sum(p => p.TaxaEntrega),
                Total = g.Sum(p => p.Total)
            })
            .ToListAsync();
        atendimentoPorTipo.AddRange(legados);

        // ---------- 2) Itens mais vendidos ----------
        var itensPedidosQuery = _db.ItensPedido
            .Include(i => i.ItemCardapio)
            .Include(i => i.Pedido)
            .Where(i => i.Pedido!.CriadoEm >= dataInicio
                        && i.Pedido.CriadoEm < dataFim
                        && i.Pedido.Status != StatusPedido.Cancelado);

        var todosItens = await itensPedidosQuery
            .GroupBy(i => new { i.ItemCardapioId, Nome = i.ItemCardapio!.Nome })
            .Select(g => new ItemMaisVendidoVM
            {
                Nome = g.Key.Nome,
                Quantidade = g.Sum(i => i.Quantidade),
                Faturamento = g.Sum(i => i.PrecoUnitario * i.Quantidade),
                EraPratoDoDia = g.Any(i => i.EraPratoDoDia)
            })
            .OrderByDescending(x => x.Quantidade)
            .Take(top)
            .ToListAsync();

        var comSugestao = await itensPedidosQuery
            .Where(i => i.EraPratoDoDia)
            .GroupBy(i => new { i.ItemCardapioId, Nome = i.ItemCardapio!.Nome })
            .Select(g => new ItemMaisVendidoVM
            {
                Nome = g.Key.Nome,
                Quantidade = g.Sum(i => i.Quantidade),
                Faturamento = g.Sum(i => i.PrecoUnitario * i.Quantidade),
                EraPratoDoDia = true
            })
            .OrderByDescending(x => x.Quantidade)
            .Take(top)
            .ToListAsync();

        var semSugestao = await itensPedidosQuery
            .Where(i => !i.EraPratoDoDia)
            .GroupBy(i => new { i.ItemCardapioId, Nome = i.ItemCardapio!.Nome })
            .Select(g => new ItemMaisVendidoVM
            {
                Nome = g.Key.Nome,
                Quantidade = g.Sum(i => i.Quantidade),
                Faturamento = g.Sum(i => i.PrecoUnitario * i.Quantidade),
                EraPratoDoDia = false
            })
            .OrderByDescending(x => x.Quantidade)
            .Take(top)
            .ToListAsync();

        return View(new RelatoriosViewModel
        {
            Inicio = dataInicio,
            Fim = dataFim.AddDays(-1),
            TopN = top,
            FaturamentoPorTipo = atendimentoPorTipo,
            ItensMaisVendidos = todosItens,
            ItensMaisVendidosSugestao = comSugestao,
            ItensMaisVendidosSemSugestao = semSugestao
        });
    }
}
