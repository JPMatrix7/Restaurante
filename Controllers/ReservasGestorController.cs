using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class ReservasGestorController : Controller
{
    private readonly ApplicationDbContext _db;
    public ReservasGestorController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index(StatusReserva? status = null)
    {
        var query = _db.Reservas
            .Include(r => r.Mesa)
            .Include(r => r.Cliente)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        var reservas = await query.OrderByDescending(r => r.DataHora).ToListAsync();
        ViewBag.StatusFiltro = status;
        return View(reservas);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmar(int id, string? observacao)
    {
        var reserva = await _db.Reservas.FindAsync(id);
        if (reserva == null) return NotFound();
        if (reserva.Status != StatusReserva.Pendente)
        {
            TempData["erro"] = "Só reservas pendentes podem ser confirmadas.";
            return RedirectToAction(nameof(Index));
        }
        reserva.Status = StatusReserva.Confirmada;
        reserva.ObservacaoGestor = observacao;
        await _db.SaveChangesAsync();
        TempData["msg"] = $"Reserva #{id} confirmada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Recusar(int id, string? observacao)
    {
        var reserva = await _db.Reservas.FindAsync(id);
        if (reserva == null) return NotFound();
        if (reserva.Status != StatusReserva.Pendente)
        {
            TempData["erro"] = "Só reservas pendentes podem ser recusadas.";
            return RedirectToAction(nameof(Index));
        }
        reserva.Status = StatusReserva.Recusada;
        reserva.ObservacaoGestor = observacao;
        await _db.SaveChangesAsync();
        TempData["msg"] = $"Reserva #{id} recusada.";
        return RedirectToAction(nameof(Index));
    }
}
