using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Helpers;
using Restaurante.Models;
using Restaurante.Models.ViewModels;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Cliente)]
public class ReservasController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReservasController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db;
        _userManager = um;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        await AplicarConfigViewBag();
        return View(new ReservaFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ReservaFormViewModel model)
    {
        var cfg = await ObterCfgAsync();
        await AplicarConfigViewBag(cfg);

        if (model.DataHora == default)
        {
            ModelState.AddModelError(nameof(model.DataHora), "Informe data e horário.");
            return View(model);
        }

        var minutosDoDia = model.DataHora.Hour * 60 + model.DataHora.Minute;

        // Regra dura: reservas só podem ocorrer dentro do turno do JANTAR.
        if (minutosDoDia < BusinessRules.MinutoMinimoReservaJantar
            || minutosDoDia >= BusinessRules.MinutoMaximoReservaJantar)
        {
            ModelState.AddModelError(nameof(model.DataHora),
                "Reservas só podem ser feitas para o turno do jantar (a partir das 17:00).");
            return View(model);
        }

        if (minutosDoDia < cfg.HorarioInicioMinutos || minutosDoDia >= cfg.HorarioFimMinutos)
        {
            ModelState.AddModelError(nameof(model.DataHora),
                $"O horário de reserva deve ser entre {FormatHora(cfg.HorarioInicioMinutos)} e {FormatHora(cfg.HorarioFimMinutos)}.");
            return View(model);
        }

        if (model.DataHora < DateTime.Now.AddMinutes(cfg.AntecedenciaMinimaMinutos))
        {
            ModelState.AddModelError(nameof(model.DataHora),
                $"A reserva precisa ser feita com pelo menos {FormatAntecedencia(cfg.AntecedenciaMinimaMinutos)} de antecedência.");
            return View(model);
        }

        if (!ModelState.IsValid) return View(model);

        var inicio = model.DataHora;
        var fim = model.DataHora.AddHours(BusinessRules.DuracaoReservaHoras);

        var mesasCompativeis = await _db.Mesas
            .Where(m => m.Ativa && m.Capacidade >= model.QuantidadePessoas)
            .OrderBy(m => m.Capacidade)
            .ThenBy(m => m.Numero)
            .ToListAsync();

        // Regra: uma mesa só pode ter uma reserva ativa por dia (Pendente ou Confirmada).
        var diaAlvo = inicio.Date;
        var idsOcupadas = await _db.Reservas
            .Where(r => (r.Status == StatusReserva.Pendente || r.Status == StatusReserva.Confirmada)
                        && r.DataReserva == diaAlvo)
            .Select(r => r.MesaId)
            .ToListAsync();

        var disponiveis = mesasCompativeis.Where(m => !idsOcupadas.Contains(m.Id)).ToList();

        if (!disponiveis.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Nenhuma mesa disponível para a quantidade de pessoas e horário informados. Tente outra data/horário.");
            return View(model);
        }

        model.MesasDisponiveis = disponiveis;
        return View("Escolher", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmar(int mesaId, DateTime dataHora, int quantidadePessoas)
    {
        var cfg = await ObterCfgAsync();

        if (dataHora < DateTime.Now.AddMinutes(cfg.AntecedenciaMinimaMinutos))
        {
            TempData["erro"] = $"A reserva precisa ser feita com no mínimo {FormatAntecedencia(cfg.AntecedenciaMinimaMinutos)} de antecedência.";
            return RedirectToAction(nameof(Index));
        }

        var minutosDoDia = dataHora.Hour * 60 + dataHora.Minute;

        if (minutosDoDia < BusinessRules.MinutoMinimoReservaJantar
            || minutosDoDia >= BusinessRules.MinutoMaximoReservaJantar)
        {
            TempData["erro"] = "Reservas só são aceitas para o turno do jantar.";
            return RedirectToAction(nameof(Index));
        }

        if (minutosDoDia < cfg.HorarioInicioMinutos || minutosDoDia >= cfg.HorarioFimMinutos)
        {
            TempData["erro"] = $"Horário fora do período permitido ({FormatHora(cfg.HorarioInicioMinutos)}–{FormatHora(cfg.HorarioFimMinutos)}).";
            return RedirectToAction(nameof(Index));
        }

        var mesa = await _db.Mesas.FindAsync(mesaId);
        if (mesa == null || !mesa.Ativa || mesa.Capacidade < quantidadePessoas)
        {
            TempData["erro"] = "Mesa inválida para essa quantidade de pessoas.";
            return RedirectToAction(nameof(Index));
        }

        var diaAlvo = dataHora.Date;
        var conflito = await _db.Reservas.AnyAsync(r =>
            r.MesaId == mesaId
            && (r.Status == StatusReserva.Pendente || r.Status == StatusReserva.Confirmada)
            && r.DataReserva == diaAlvo);

        if (conflito)
        {
            TempData["erro"] = "Esta mesa já está reservada para essa noite. Tente outra.";
            return RedirectToAction(nameof(Index));
        }

        var userId = _userManager.GetUserId(User)!;
        var novaReserva = new ReservaMesa
        {
            MesaId = mesaId,
            ClienteId = userId,
            DataHora = dataHora,
            QuantidadePessoas = quantidadePessoas,
            Status = StatusReserva.Pendente,
            Turno = Turno.Jantar,
            CodigoConfirmacao = GerarCodigoConfirmacao()
        };
        _db.Reservas.Add(novaReserva);
        await _db.SaveChangesAsync();

        TempData["msg"] = $"Reserva solicitada (código {novaReserva.CodigoConfirmacao}) na mesa {mesa.Numero} para {dataHora:dd/MM/yyyy HH:mm}. Aguardando confirmação do restaurante.";
        return RedirectToAction(nameof(Minhas));
    }

    public async Task<IActionResult> Minhas()
    {
        var userId = _userManager.GetUserId(User)!;
        var reservas = await _db.Reservas
            .Include(r => r.Mesa)
            .Where(r => r.ClienteId == userId)
            .OrderByDescending(r => r.DataHora)
            .ToListAsync();
        return View(reservas);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var reserva = await _db.Reservas.FirstOrDefaultAsync(r => r.Id == id && r.ClienteId == userId);
        if (reserva == null) return RedirectToAction(nameof(Minhas));

        if (reserva.Status != StatusReserva.Pendente && reserva.Status != StatusReserva.Confirmada)
        {
            TempData["erro"] = "Esta reserva não pode mais ser cancelada.";
            return RedirectToAction(nameof(Minhas));
        }

        reserva.Status = StatusReserva.Cancelada;
        await _db.SaveChangesAsync();
        TempData["msg"] = "Reserva cancelada.";
        return RedirectToAction(nameof(Minhas));
    }

    // ----- helpers privados -----

    private async Task<ConfiguracaoReserva> ObterCfgAsync()
        => await _db.ConfiguracoesReserva.FirstOrDefaultAsync()
           ?? new ConfiguracaoReserva
           {
               AntecedenciaMinimaMinutos = BusinessRules.AntecedenciaMinimaDefaultMinutos,
               HorarioInicioMinutos = BusinessRules.HorarioInicioReservaDefaultMinutos,
               HorarioFimMinutos = BusinessRules.HorarioFimReservaDefaultMinutos
           };

    private async Task AplicarConfigViewBag(ConfiguracaoReserva? cfg = null)
    {
        cfg ??= await ObterCfgAsync();
        var baseDay = DateTime.Today.AddDays(1).AddMinutes(cfg.HorarioInicioMinutos);
        ViewBag.DataPadrao = baseDay.ToString("yyyy-MM-ddTHH:mm");
        ViewBag.HorarioInicio = FormatHora(cfg.HorarioInicioMinutos);
        ViewBag.HorarioFim = FormatHora(cfg.HorarioFimMinutos);
        ViewBag.Antecedencia = FormatAntecedencia(cfg.AntecedenciaMinimaMinutos);
    }

    private static string FormatHora(int minutos)
    {
        if (minutos >= 1440) return "24:00";
        return $"{minutos / 60:D2}:{minutos % 60:D2}";
    }

    private static string FormatAntecedencia(int minutos)
    {
        var h = minutos / 60;
        var m = minutos % 60;
        if (h > 0 && m > 0) return $"{h}h{m:D2}min";
        if (h > 0) return $"{h}h";
        return $"{m}min";
    }

    private static string GerarCodigoConfirmacao()
    {
        // 8 caracteres alfanuméricos (maiúsculos), fácil de digitar.
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var bytes = Guid.NewGuid().ToByteArray();
        var sb = new System.Text.StringBuilder(8);
        for (int i = 0; i < 8; i++) sb.Append(chars[bytes[i] % chars.Length]);
        return sb.ToString();
    }
}
