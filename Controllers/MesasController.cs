using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class MesasController : Controller
{
    private readonly ApplicationDbContext _db;
    public MesasController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
    {
        var mesas = await _db.Mesas
            .OrderBy(m => m.Numero)
            .Select(m => new
            {
                Mesa = m,
                Reservadas = m.Reservas.Count(r =>
                    (r.Status == StatusReserva.Pendente || r.Status == StatusReserva.Confirmada)
                    && r.DataHora >= DateTime.Now)
            })
            .ToListAsync();

        ViewBag.DadosMesas = mesas;
        return View();
    }

    public IActionResult Create() => View(new Mesa());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Mesa model)
    {
        if (!ModelState.IsValid) return View(model);
        if (await _db.Mesas.AnyAsync(m => m.Numero == model.Numero))
        {
            ModelState.AddModelError(nameof(Mesa.Numero), "Já existe uma mesa com este número.");
            return View(model);
        }
        _db.Mesas.Add(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Mesa cadastrada.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var mesa = await _db.Mesas.FindAsync(id);
        if (mesa == null) return NotFound();
        return View(mesa);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Mesa model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        if (await _db.Mesas.AnyAsync(m => m.Numero == model.Numero && m.Id != model.Id))
        {
            ModelState.AddModelError(nameof(Mesa.Numero), "Já existe uma mesa com este número.");
            return View(model);
        }
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Mesa atualizada.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var mesa = await _db.Mesas.FindAsync(id);
        if (mesa == null) return NotFound();
        return View(mesa);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var mesa = await _db.Mesas.Include(m => m.Reservas).FirstOrDefaultAsync(m => m.Id == id);
        if (mesa != null)
        {
            if (mesa.Reservas.Any(r =>
                (r.Status == StatusReserva.Pendente || r.Status == StatusReserva.Confirmada)
                && r.DataHora >= DateTime.Now))
            {
                TempData["erro"] = "Não é possível excluir uma mesa com reservas futuras ativas.";
                return RedirectToAction(nameof(Index));
            }
            _db.Mesas.Remove(mesa);
            await _db.SaveChangesAsync();
            TempData["msg"] = "Mesa removida.";
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Reservas(int id)
    {
        var mesa = await _db.Mesas
            .Include(m => m.Reservas.OrderByDescending(r => r.DataHora))
                .ThenInclude(r => r.Cliente)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (mesa == null) return NotFound();
        return View(mesa);
    }
}
