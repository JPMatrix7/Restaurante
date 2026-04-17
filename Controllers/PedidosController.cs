using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Cliente)]
public class PedidosController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public PedidosController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db;
        _userManager = um;
    }

    public async Task<IActionResult> Meus()
    {
        var userId = _userManager.GetUserId(User)!;
        var pedidos = await _db.Pedidos
            .Include(p => p.Itens).ThenInclude(i => i.ItemCardapio)
            .Include(p => p.Atendimento)
            .Where(p => p.ClienteId == userId)
            .OrderByDescending(p => p.CriadoEm)
            .ToListAsync();
        return View(pedidos);
    }
}
