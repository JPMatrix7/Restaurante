using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class TaxasDeliveryController : Controller
{
    private readonly ApplicationDbContext _db;
    public TaxasDeliveryController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
        => View(await _db.TaxasDelivery.OrderBy(t => t.Modalidade).ThenBy(t => t.Turno).ToListAsync());

    public IActionResult Create() => View(new TaxaDelivery());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaxaDelivery model)
    {
        if (!ModelState.IsValid) return View(model);
        _db.TaxasDelivery.Add(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Taxa cadastrada.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var t = await _db.TaxasDelivery.FindAsync(id);
        if (t == null) return NotFound();
        return View(t);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TaxaDelivery model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Taxa atualizada.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var t = await _db.TaxasDelivery.FindAsync(id);
        if (t == null) return NotFound();
        return View(t);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var t = await _db.TaxasDelivery.FindAsync(id);
        if (t != null)
        {
            _db.TaxasDelivery.Remove(t);
            await _db.SaveChangesAsync();
            TempData["msg"] = "Taxa removida.";
        }
        return RedirectToAction(nameof(Index));
    }
}
