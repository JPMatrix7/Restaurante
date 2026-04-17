using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class SugestoesController : Controller
{
    private readonly ApplicationDbContext _db;
    public SugestoesController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
    {
        var hoje = DateTime.Today;
        var sugestoes = await _db.SugestoesChefe
            .Include(s => s.ItemCardapio)
            .Where(s => s.Data >= hoje.AddDays(-7))
            .OrderByDescending(s => s.Data)
            .ThenBy(s => s.Turno)
            .ToListAsync();
        return View(sugestoes);
    }

    public async Task<IActionResult> Create()
    {
        await CarregarViewBag();
        return View(new SugestaoChefe { Data = DateTime.Today });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SugestaoChefe model)
    {
        if (!ModelState.IsValid)
        {
            await CarregarViewBag();
            return View(model);
        }

        // Item escolhido deve ser do mesmo turno da sugestão.
        var item = await _db.ItensCardapio.FindAsync(model.ItemCardapioId);
        if (item == null || item.Turno != model.Turno)
        {
            ModelState.AddModelError(nameof(model.ItemCardapioId),
                "O item escolhido precisa pertencer ao turno selecionado.");
            await CarregarViewBag();
            return View(model);
        }

        // Regra: apenas 1 por (Data, Turno). Checa antes de tentar salvar.
        model.Data = model.Data.Date;
        var conflito = await _db.SugestoesChefe
            .AnyAsync(s => s.Data == model.Data && s.Turno == model.Turno);
        if (conflito)
        {
            ModelState.AddModelError(string.Empty,
                $"Já existe uma sugestão para {model.Turno} em {model.Data:dd/MM/yyyy}. Remova-a antes de cadastrar outra.");
            await CarregarViewBag();
            return View(model);
        }

        _db.SugestoesChefe.Add(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Sugestão do chefe definida.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var s = await _db.SugestoesChefe.FindAsync(id);
        if (s != null)
        {
            _db.SugestoesChefe.Remove(s);
            await _db.SaveChangesAsync();
            TempData["msg"] = "Sugestão removida.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task CarregarViewBag()
    {
        var itens = await _db.ItensCardapio
            .Where(i => i.Ativo)
            .OrderBy(i => i.Turno).ThenBy(i => i.Nome)
            .ToListAsync();
        ViewBag.ItensAlmoco = itens.Where(i => i.Turno == Turno.Almoco)
            .Select(i => new SelectListItem($"{i.Nome} — R$ {i.Preco:F2}", i.Id.ToString())).ToList();
        ViewBag.ItensJantar = itens.Where(i => i.Turno == Turno.Jantar)
            .Select(i => new SelectListItem($"{i.Nome} — R$ {i.Preco:F2}", i.Id.ToString())).ToList();
    }
}
