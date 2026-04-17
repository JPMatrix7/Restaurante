using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Helpers;
using Restaurante.Models;
using Restaurante.Models.ViewModels;

namespace Restaurante.Controllers;

[Authorize(Roles = Roles.Cliente)]
public class CarrinhoController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CarrinhoController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db;
        _userManager = um;
    }

    public async Task<IActionResult> Index()
    {
        var vm = await MontarAsync();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Adicionar(int itemId, int quantidade = 1, string? retorno = null)
    {
        var item = await _db.ItensCardapio.FirstOrDefaultAsync(i => i.Id == itemId && i.Ativo);
        if (item == null)
        {
            TempData["erro"] = "Item indisponível.";
            return Redirect(retorno ?? Url.Action("Index", "Home")!);
        }

        // Regra de negócio: um pedido tem itens de APENAS um turno.
        // Se já existe carrinho com outro turno, bloqueia e orienta o cliente.
        var carrinho = HttpContext.Session.Obter();
        if (carrinho.Any())
        {
            var turnoCarrinho = await _db.ItensCardapio
                .Where(x => carrinho.Keys.Contains(x.Id))
                .Select(x => (Turno?)x.Turno)
                .FirstOrDefaultAsync();

            if (turnoCarrinho.HasValue && turnoCarrinho.Value != item.Turno)
            {
                TempData["erro"] =
                    $"Seu carrinho contém itens do {turnoCarrinho} e você tentou adicionar um item do {item.Turno}. " +
                    "Finalize ou esvazie o carrinho atual antes de misturar turnos.";
                return Redirect(retorno ?? Url.Action("Index", "Home")!);
            }
        }

        HttpContext.Session.Adicionar(itemId, Math.Max(1, quantidade));
        TempData["msg"] = "Item adicionado ao carrinho.";
        return Redirect(retorno ?? Url.Action("Index", "Home")!);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Atualizar(int itemId, int quantidade)
    {
        HttpContext.Session.DefinirQuantidade(itemId, quantidade);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Remover(int itemId)
    {
        HttpContext.Session.Remover(itemId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Limpar()
    {
        HttpContext.Session.Limpar();
        TempData["msg"] = "Carrinho esvaziado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Finalizar(CarrinhoViewModel vm)
    {
        var userId = _userManager.GetUserId(User)!;
        var carrinho = HttpContext.Session.Obter();
        if (!carrinho.Any())
        {
            TempData["erro"] = "Carrinho vazio.";
            return RedirectToAction(nameof(Index));
        }

        var itens = await _db.ItensCardapio.Where(i => carrinho.Keys.Contains(i.Id)).ToListAsync();
        if (!itens.Any())
        {
            TempData["erro"] = "Nenhum item válido no carrinho.";
            return RedirectToAction(nameof(Index));
        }

        // Todos os itens devem ser do mesmo turno
        var turno = itens.First().Turno;
        if (itens.Any(i => i.Turno != turno))
        {
            TempData["erro"] = "O carrinho tem itens de turnos diferentes. Remova itens de um dos turnos antes de finalizar.";
            return RedirectToAction(nameof(Index));
        }

        var ehDelivery = vm.Tipo == TipoPedido.Delivery || vm.Tipo == TipoPedido.DeliveryAplicativo;
        if (ehDelivery)
        {
            if (vm.EnderecoClienteId == null && string.IsNullOrWhiteSpace(vm.EnderecoManual))
            {
                TempData["erro"] = "Selecione ou informe um endereço de entrega.";
                return RedirectToAction(nameof(Index));
            }
            if (vm.Tipo == TipoPedido.Delivery && vm.TaxaDeliveryId == null)
            {
                TempData["erro"] = "Escolha a modalidade de delivery próprio.";
                return RedirectToAction(nameof(Index));
            }
            if (vm.Tipo == TipoPedido.DeliveryAplicativo && vm.AplicativoParceiroId == null)
            {
                TempData["erro"] = "Escolha o aplicativo parceiro.";
                return RedirectToAction(nameof(Index));
            }
        }

        string? enderecoFinal = null;
        if (ehDelivery)
        {
            if (vm.EnderecoClienteId.HasValue)
            {
                var end = await _db.EnderecoClientes
                    .FirstOrDefaultAsync(e => e.Id == vm.EnderecoClienteId.Value && e.ClienteId == userId);
                enderecoFinal = end?.Logradouro;
            }
            else if (!string.IsNullOrWhiteSpace(vm.EnderecoManual))
            {
                // "Cadastrar novo endereço" selecionado: salva no histórico do cliente
                // para que ele possa reutilizar em pedidos futuros.
                var novoEndereco = new EnderecoCliente
                {
                    ClienteId = userId,
                    Logradouro = vm.EnderecoManual.Trim(),
                    Principal = false
                };
                _db.EnderecoClientes.Add(novoEndereco);
                await _db.SaveChangesAsync();
                enderecoFinal = novoEndereco.Logradouro;
            }
        }

        var pedido = new Pedido
        {
            ClienteId = userId,
            Turno = turno,
            Tipo = vm.Tipo,
            EnderecoEntrega = enderecoFinal,
            Status = StatusPedido.Pendente
        };

        // Sugestão do chefe VIGENTE para o dia/turno do pedido (regra: só hoje e só no turno).
        var hoje = DateTime.Today;
        var sugestaoHoje = await _db.SugestoesChefe
            .Where(s => s.Data == hoje && s.Turno == turno)
            .Select(s => (int?)s.ItemCardapioId)
            .FirstOrDefaultAsync();

        decimal subtotal = 0, desconto = 0;
        foreach (var (itemId, qtd) in carrinho)
        {
            var item = itens.FirstOrDefault(x => x.Id == itemId);
            if (item == null || qtd < 1) continue;

            var linha = item.Preco * qtd;
            var ehSugestaoHoje = sugestaoHoje.HasValue && sugestaoHoje.Value == item.Id;
            if (ehSugestaoHoje) desconto += linha * BusinessRules.DescontoPratoDoDia;
            subtotal += linha;

            pedido.Itens.Add(new ItemPedido
            {
                ItemCardapioId = item.Id,
                Quantidade = qtd,
                PrecoUnitario = item.Preco,
                EraPratoDoDia = ehSugestaoHoje
            });
        }

        decimal taxa = 0;
        Atendimento atendimento;

        if (vm.Tipo == TipoPedido.Local)
        {
            atendimento = new AtendimentoPresencial();
        }
        else if (vm.Tipo == TipoPedido.Delivery && vm.TaxaDeliveryId.HasValue)
        {
            var t = await _db.TaxasDelivery.FindAsync(vm.TaxaDeliveryId.Value);
            taxa = t?.Valor ?? 0;
            pedido.ModalidadeDelivery = t?.Modalidade;
            atendimento = new AtendimentoDeliveryProprio
            {
                EnderecoEntrega = enderecoFinal ?? "",
                ModalidadeDescricao = t?.Modalidade,
                TaxaFixa = taxa
            };
        }
        else if (vm.Tipo == TipoPedido.DeliveryAplicativo && vm.AplicativoParceiroId.HasValue)
        {
            var app = await _db.AplicativosParceiros.FindAsync(vm.AplicativoParceiroId.Value);
            if (app == null)
            {
                TempData["erro"] = "Aplicativo inválido.";
                return RedirectToAction(nameof(Index));
            }
            var comissao = subtotal * app.Comissao;
            taxa = app.TaxaFixa + comissao;
            pedido.ModalidadeDelivery = app.Nome;
            atendimento = new AtendimentoDeliveryAplicativo
            {
                EnderecoEntrega = enderecoFinal ?? "",
                AplicativoParceiroId = app.Id,
                ComissaoPercentual = app.Comissao,
                TaxaFixa = app.TaxaFixa
            };
        }
        else
        {
            TempData["erro"] = "Dados de atendimento inválidos.";
            return RedirectToAction(nameof(Index));
        }

        pedido.Atendimento = atendimento;
        pedido.Subtotal = subtotal;
        pedido.Desconto = desconto;
        pedido.TaxaEntrega = taxa;
        pedido.Total = subtotal - desconto + taxa;

        _db.Pedidos.Add(pedido);
        await _db.SaveChangesAsync();

        HttpContext.Session.Limpar();
        TempData["msg"] = $"Pedido #{pedido.Id} registrado. Total: R$ {pedido.Total:F2}";
        return RedirectToAction("Meus", "Pedidos");
    }

    // ---- helpers ----

    private async Task<CarrinhoViewModel> MontarAsync()
    {
        var userId = _userManager.GetUserId(User)!;
        var carrinho = HttpContext.Session.Obter();

        var ids = carrinho.Keys.ToList();
        var itens = ids.Any()
            ? await _db.ItensCardapio.Where(i => ids.Contains(i.Id)).ToListAsync()
            : new List<ItemCardapio>();

        var linhas = itens.Select(i => new CarrinhoLinhaVM
        {
            ItemId = i.Id,
            Nome = i.Nome,
            Descricao = i.Descricao,
            Preco = i.Preco,
            PratoDoDia = i.PratoDoDia,
            Turno = i.Turno,
            Quantidade = carrinho[i.Id]
        }).ToList();

        var turnoCarrinho = linhas.FirstOrDefault()?.Turno ?? Turno.Almoco;

        var modalidades = await _db.TaxasDelivery
            .Where(t => t.Ativa && t.Turno == turnoCarrinho)
            .OrderBy(t => t.Modalidade).ToListAsync();

        var enderecos = await _db.EnderecoClientes
            .Where(e => e.ClienteId == userId)
            .OrderByDescending(e => e.Principal).ToListAsync();

        var apps = await _db.AplicativosParceiros
            .Where(a => a.Ativo).OrderBy(a => a.Nome).ToListAsync();

        return new CarrinhoViewModel
        {
            Linhas = linhas,
            Tipo = TipoPedido.Local,
            Modalidades = modalidades.Select(m => new SelectListItem(
                $"{m.Modalidade} — R$ {m.Valor:F2}", m.Id.ToString())).ToList(),
            Aplicativos = apps.Select(a => new SelectListItem(a.Nome, a.Id.ToString())).ToList(),
            EnderecosDisponiveis = enderecos.Select(e => new SelectListItem(
                e.Logradouro + (e.Principal ? " (principal)" : ""), e.Id.ToString())).ToList()
        };
    }
}
