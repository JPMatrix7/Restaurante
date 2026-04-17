using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Helpers;
using Restaurante.Models;
using Restaurante.Models.ViewModels;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Gestor)]
public class ConfiguracoesController : Controller
{
    private readonly ApplicationDbContext _db;
    public ConfiguracoesController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
    {
        var cfg = await _db.ConfiguracoesReserva.FirstOrDefaultAsync()
                  ?? new ConfiguracaoReserva
                  {
                      AntecedenciaMinimaMinutos = BusinessRules.AntecedenciaMinimaDefaultMinutos,
                      HorarioInicioMinutos = BusinessRules.HorarioInicioReservaDefaultMinutos,
                      HorarioFimMinutos = BusinessRules.HorarioFimReservaDefaultMinutos
                  };
        return View(ConfiguracaoReservaViewModel.FromEntity(cfg));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ConfiguracaoReservaViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var inicioMin = ConfiguracaoReservaViewModel.ParseMinutos(model.HorarioInicio);
        var fimMin = ConfiguracaoReservaViewModel.ParseMinutos(model.HorarioFim);

        if (fimMin <= inicioMin)
        {
            ModelState.AddModelError(nameof(model.HorarioFim), "O horário de fim deve ser após o horário de início.");
            return View(model);
        }

        var cfg = await _db.ConfiguracoesReserva.FirstOrDefaultAsync();
        if (cfg == null)
        {
            _db.ConfiguracoesReserva.Add(new ConfiguracaoReserva
            {
                AntecedenciaMinimaMinutos = model.AntecedenciaTotalMinutos,
                HorarioInicioMinutos = inicioMin,
                HorarioFimMinutos = fimMin
            });
        }
        else
        {
            cfg.AntecedenciaMinimaMinutos = model.AntecedenciaTotalMinutos;
            cfg.HorarioInicioMinutos = inicioMin;
            cfg.HorarioFimMinutos = fimMin;
        }
        await _db.SaveChangesAsync();
        TempData["msg"] = "Configuração salva.";
        return RedirectToAction(nameof(Index));
    }
}
