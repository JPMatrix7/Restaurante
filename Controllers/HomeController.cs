using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(
        string? buscaAlmoco = null, CategoriaPrato? catAlmoco = null,
        string? buscaJantar = null, CategoriaPrato? catJantar = null,
        string? turno = "almoco")
    {
        var todos = await _db.ItensCardapio
            .Where(i => i.Ativo)
            .OrderByDescending(i => i.PratoDoDia)
            .ThenBy(i => i.Nome)
            .ToListAsync();

        // ===== ALMOÇO =====
        var almoco = todos.Where(i => i.Turno == Turno.Almoco);
        if (!string.IsNullOrWhiteSpace(buscaAlmoco))
        {
            var t = buscaAlmoco.Trim();
            almoco = almoco.Where(i =>
                i.Nome.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                i.Descricao.Contains(t, StringComparison.OrdinalIgnoreCase));
        }
        if (catAlmoco.HasValue)
            almoco = almoco.Where(i => i.Categoria == catAlmoco.Value);

        var listaAlmoco = almoco.ToList();

        // ===== JANTAR =====
        var jantar = todos.Where(i => i.Turno == Turno.Jantar);
        if (!string.IsNullOrWhiteSpace(buscaJantar))
        {
            var t = buscaJantar.Trim();
            jantar = jantar.Where(i =>
                i.Nome.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                i.Descricao.Contains(t, StringComparison.OrdinalIgnoreCase));
        }
        if (catJantar.HasValue)
            jantar = jantar.Where(i => i.Categoria == catJantar.Value);

        var listaJantar = jantar.ToList();

        // Sugestão do chefe VIGENTE no dia (entidade SugestaoChefe). Fallback: PratoDoDia.
        var hoje = DateTime.Today;
        var sugestoesHoje = await _db.SugestoesChefe
            .Where(s => s.Data == hoje)
            .Include(s => s.ItemCardapio)
            .ToListAsync();

        var sugAlmoco = sugestoesHoje.FirstOrDefault(s => s.Turno == Turno.Almoco)?.ItemCardapio;
        var sugJantar = sugestoesHoje.FirstOrDefault(s => s.Turno == Turno.Jantar)?.ItemCardapio;

        ViewBag.Almoco = listaAlmoco;
        ViewBag.Jantar = listaJantar;
        ViewBag.SugestaoAlmoco = sugAlmoco ?? listaAlmoco.FirstOrDefault(i => i.PratoDoDia);
        ViewBag.SugestaoJantar = sugJantar ?? listaJantar.FirstOrDefault(i => i.PratoDoDia);

        ViewBag.BuscaAlmoco = buscaAlmoco;
        ViewBag.BuscaJantar = buscaJantar;
        ViewBag.CatAlmoco = catAlmoco;
        ViewBag.CatJantar = catJantar;
        ViewBag.TemFiltroAlmoco = !string.IsNullOrWhiteSpace(buscaAlmoco) || catAlmoco.HasValue;
        ViewBag.TemFiltroJantar = !string.IsNullOrWhiteSpace(buscaJantar) || catJantar.HasValue;
        ViewBag.TurnoAtivo = turno?.ToLower() == "jantar" ? "jantar" : "almoco";

        return View();
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
