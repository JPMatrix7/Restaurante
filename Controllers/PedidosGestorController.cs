using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class PedidosGestorController : Controller
{
    private readonly ApplicationDbContext _db;
    public PedidosGestorController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index(StatusPedido? status = null)
    {
        var query = _db.Pedidos
            .Include(p => p.Itens).ThenInclude(i => i.ItemCardapio)
            .Include(p => p.Cliente)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var pedidos = await query.OrderByDescending(p => p.CriadoEm).ToListAsync();
        ViewBag.StatusFiltro = status;
        return View(pedidos);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AtualizarStatus(int id, StatusPedido novoStatus)
    {
        var pedido = await _db.Pedidos.FindAsync(id);
        if (pedido == null) return NotFound();

        pedido.Status = novoStatus;
        await _db.SaveChangesAsync();

        var label = novoStatus switch
        {
            StatusPedido.Preparando => "aprovado",
            StatusPedido.Pronto => "marcado como pronto",
            StatusPedido.Cancelado => "cancelado",
            StatusPedido.Entregue => "marcado como entregue",
            _ => "atualizado"
        };

        TempData["msg"] = $"Pedido #{id} {label}.";
        return RedirectToAction(nameof(Index));
    }
}
