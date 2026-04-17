using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class AplicativosController : Controller
{
    private readonly ApplicationDbContext _db;
    public AplicativosController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
        => View(await _db.AplicativosParceiros.OrderBy(a => a.Nome).ToListAsync());

    public IActionResult Create() => View(new AplicativoParceiro());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AplicativoParceiro model)
    {
        if (!ModelState.IsValid) return View(model);
        _db.AplicativosParceiros.Add(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Aplicativo cadastrado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var a = await _db.AplicativosParceiros.FindAsync(id);
        if (a == null) return NotFound();
        return View(a);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AplicativoParceiro model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Aplicativo atualizado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var a = await _db.AplicativosParceiros.FindAsync(id);
        if (a == null) return NotFound();
        return View(a);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var a = await _db.AplicativosParceiros.FindAsync(id);
        if (a == null) return RedirectToAction(nameof(Index));

        // Se existir algum atendimento vinculado, apenas desativa
        var emUso = await _db.Atendimentos
            .OfType<AtendimentoDeliveryAplicativo>()
            .AnyAsync(x => x.AplicativoParceiroId == id);

        if (emUso)
        {
            a.Ativo = false;
            await _db.SaveChangesAsync();
            TempData["msg"] = "Aplicativo já vinculado a pedidos — foi desativado em vez de removido.";
        }
        else
        {
            _db.AplicativosParceiros.Remove(a);
            await _db.SaveChangesAsync();
            TempData["msg"] = "Aplicativo removido.";
        }
        return RedirectToAction(nameof(Index));
    }
}
