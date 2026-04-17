using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Cliente)]
public class EnderecosController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public EnderecosController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db;
        _userManager = um;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var enderecos = await _db.EnderecoClientes
            .Where(e => e.ClienteId == userId)
            .OrderByDescending(e => e.Principal)
            .ThenBy(e => e.Logradouro)
            .ToListAsync();
        return View(enderecos);
    }

    public IActionResult Create() => View(new EnderecoCliente());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EnderecoCliente model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = _userManager.GetUserId(User)!;
        model.ClienteId = userId;

        if (model.Principal)
        {
            var outros = await _db.EnderecoClientes
                .Where(e => e.ClienteId == userId && e.Principal).ToListAsync();
            outros.ForEach(e => e.Principal = false);
        }

        var temAlgum = await _db.EnderecoClientes.AnyAsync(e => e.ClienteId == userId);
        if (!temAlgum) model.Principal = true;

        _db.EnderecoClientes.Add(model);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Endereço cadastrado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var e = await _db.EnderecoClientes.FirstOrDefaultAsync(x => x.Id == id && x.ClienteId == userId);
        if (e == null) return NotFound();
        return View(e);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EnderecoCliente model)
    {
        var userId = _userManager.GetUserId(User)!;
        if (!ModelState.IsValid) return View(model);

        var existing = await _db.EnderecoClientes.FirstOrDefaultAsync(x => x.Id == id && x.ClienteId == userId);
        if (existing == null) return NotFound();

        if (model.Principal && !existing.Principal)
        {
            var outros = await _db.EnderecoClientes
                .Where(e => e.ClienteId == userId && e.Principal && e.Id != id).ToListAsync();
            outros.ForEach(e => e.Principal = false);
        }

        existing.Logradouro = model.Logradouro;
        existing.Principal = model.Principal;
        await _db.SaveChangesAsync();
        TempData["msg"] = "Endereço atualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var e = await _db.EnderecoClientes.FirstOrDefaultAsync(x => x.Id == id && x.ClienteId == userId);
        if (e != null)
        {
            _db.EnderecoClientes.Remove(e);
            await _db.SaveChangesAsync();

            if (e.Principal)
            {
                var primeiro = await _db.EnderecoClientes.FirstOrDefaultAsync(x => x.ClienteId == userId);
                if (primeiro != null) { primeiro.Principal = true; await _db.SaveChangesAsync(); }
            }
            TempData["msg"] = "Endereço removido.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DefinirPrincipal(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var todos = await _db.EnderecoClientes.Where(e => e.ClienteId == userId).ToListAsync();
        todos.ForEach(e => e.Principal = e.Id == id);
        await _db.SaveChangesAsync();
        TempData["msg"] = "Endereço principal atualizado.";
        return RedirectToAction(nameof(Index));
    }
}
