using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class IngredientesController : Controller
{
    private readonly ApplicationDbContext _db;
    public IngredientesController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
        => View(await _db.Ingredientes.OrderBy(i => i.Nome).ToListAsync());

    public IActionResult Create() => View(new Ingrediente());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Ingrediente model)
    {
        if (!ModelState.IsValid) return View(model);
        _db.Ingredientes.Add(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Ingrediente cadastrado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var i = await _db.Ingredientes.FindAsync(id);
        if (i == null) return NotFound();
        return View(i);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Ingrediente model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Ingrediente atualizado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var i = await _db.Ingredientes
            .Include(x => x.Itens)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (i == null) return NotFound();
        return View(i);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var i = await _db.Ingredientes
            .Include(x => x.Itens)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (i == null) return RedirectToAction(nameof(Index));

        if (i.Itens.Any())
        {
            TempData["erro"] = $"Ingrediente está vinculado a {i.Itens.Count} item(ns) do cardápio. Remova as associações primeiro.";
            return RedirectToAction(nameof(Index));
        }

        _db.Ingredientes.Remove(i);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Ingrediente removido.";
        return RedirectToAction(nameof(Index));
    }
}
