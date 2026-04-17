using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class GestaoController : Controller
{
    private readonly ApplicationDbContext _db;
    public GestaoController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index(string periodo = "hoje")
    {
        var (inicio, fim) = ResolverPeriodo(periodo);

        ViewBag.TotalItens = await _db.ItensCardapio.CountAsync();
        ViewBag.TotalMesas = await _db.Mesas.CountAsync();

        ViewBag.PedidosPeriodo = await _db.Pedidos
            .CountAsync(p => p.CriadoEm >= inicio && p.CriadoEm < fim);

        ViewBag.ReservasPeriodo = await _db.Reservas
            .CountAsync(r => r.DataHora >= inicio && r.DataHora < fim);

        ViewBag.FaturamentoPeriodo = await _db.Pedidos
            .Where(p => p.CriadoEm >= inicio && p.CriadoEm < fim && p.Status != StatusPedido.Cancelado)
            .SumAsync(p => (decimal?)p.Total) ?? 0m;

        ViewBag.Periodo = periodo;
        ViewBag.PeriodoLabel = periodo switch
        {
            "semana" => "esta semana",
            "mes" => "este mês",
            _ => "hoje"
        };
        return View();
    }

    private static (DateTime inicio, DateTime fim) ResolverPeriodo(string periodo)
    {
        var hoje = DateTime.Today;
        return periodo switch
        {
            "semana" => (hoje.AddDays(-(int)hoje.DayOfWeek), hoje.AddDays(7 - (int)hoje.DayOfWeek)),
            "mes" => (new DateTime(hoje.Year, hoje.Month, 1),
                      new DateTime(hoje.Year, hoje.Month, 1).AddMonths(1)),
            _ => (hoje, hoje.AddDays(1))
        };
    }
}
