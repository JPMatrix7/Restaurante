using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class CardapioController : Controller
{
    private readonly ApplicationDbContext _db;
    public CardapioController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
        => View(await _db.ItensCardapio.OrderBy(i => i.Turno).ThenBy(i => i.Nome).ToListAsync());

    public async Task<IActionResult> Create()
    {
        await CarregarIngredientes();
        return View(new ItemCardapio());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ItemCardapio model, int[]? ingredienteIds)
    {
        if (!ModelState.IsValid)
        {
            await CarregarIngredientes(ingredienteIds);
            return View(model);
        }

        if (ingredienteIds?.Length > 0)
        {
            var ings = await _db.Ingredientes.Where(i => ingredienteIds.Contains(i.Id)).ToListAsync();
            foreach (var ing in ings) model.Ingredientes.Add(ing);
        }

        _db.ItensCardapio.Add(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Item cadastrado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _db.ItensCardapio
            .Include(i => i.Ingredientes)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (item == null) return NotFound();

        await CarregarIngredientes(item.Ingredientes.Select(ing => ing.Id).ToArray());
        return View(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ItemCardapio model, int[]? ingredienteIds)
    {
        if (id != model.Id) return BadRequest();

        var atual = await _db.ItensCardapio
            .Include(i => i.Ingredientes)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (atual == null) return NotFound();

        if (!ModelState.IsValid)
        {
            await CarregarIngredientes(ingredienteIds);
            return View(model);
        }

        atual.Nome = model.Nome;
        atual.Descricao = model.Descricao;
        atual.Preco = model.Preco;
        atual.Turno = model.Turno;
        atual.Categoria = model.Categoria;
        atual.PratoDoDia = model.PratoDoDia;
        atual.Ativo = model.Ativo;

        // Sincroniza ingredientes (N–N)
        atual.Ingredientes.Clear();
        if (ingredienteIds?.Length > 0)
        {
            var ings = await _db.Ingredientes.Where(i => ingredienteIds.Contains(i.Id)).ToListAsync();
            foreach (var ing in ings) atual.Ingredientes.Add(ing);
        }

        await _db.SaveChangesAsync();
        TempData["msg"] = "Item atualizado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.ItensCardapio.FindAsync(id);
        if (item == null) return NotFound();
        return View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _db.ItensCardapio.FindAsync(id);
        if (item != null)
        {
            _db.ItensCardapio.Remove(item);
            await _db.SaveChangesAsync();
            TempData["msg"] = "Item removido.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task CarregarIngredientes(int[]? selecionados = null)
    {
        ViewBag.TodosIngredientes = await _db.Ingredientes.OrderBy(i => i.Nome).ToListAsync();
        ViewBag.IngredientesSelecionados = selecionados ?? Array.Empty<int>();
    }
}
