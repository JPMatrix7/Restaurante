using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;
using Restaurante.Models.ViewModels;

namespace Restaurante.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [AllowAnonymous]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        // Impede duplicidade e protege contra promoção indevida para Gestor
        if (await _userManager.FindByEmailAsync(model.Email) != null)
        {
            ModelState.AddModelError(nameof(model.Email), "E-mail já cadastrado.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            NomeCompleto = model.NomeCompleto,
            Telefone = model.Telefone,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Senha);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors) ModelState.AddModelError(string.Empty, err.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, Roles.Cliente);

        // Cria perfil de cliente (1–1) junto com o registro
        _db.PerfisCliente.Add(new PerfilCliente
        {
            UsuarioId = user.Id,
            AceitaPromocoes = true
        });
        await _db.SaveChangesAsync();

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["msg"] = $"Bem-vindo(a), {user.NomeCompleto}! Sua conta foi criada.";
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _signInManager.PasswordSignInAsync(model.Email, model.Senha, model.Lembrar, false);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user != null && await _userManager.IsInRoleAsync(user, Roles.Gestor))
            return RedirectToAction("Index", "Gestao");

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied() => View();

    // ------------------------- Perfil do usuário -------------------------

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Perfil()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        ViewBag.AlterarSenha = new AlterarSenhaViewModel();
        return View(new EditarPerfilViewModel
        {
            NomeCompleto = user.NomeCompleto,
            Email = user.Email ?? string.Empty,
            Telefone = user.Telefone
        });
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Perfil(EditarPerfilViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (!ModelState.IsValid)
        {
            ViewBag.AlterarSenha = new AlterarSenhaViewModel();
            return View(model);
        }

        // Se mudou o email, confirma que não está em uso por outra conta
        if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
        {
            var emUso = await _userManager.FindByEmailAsync(model.Email);
            if (emUso != null && emUso.Id != user.Id)
            {
                ModelState.AddModelError(nameof(model.Email), "Este e-mail já está sendo usado por outra conta.");
                ViewBag.AlterarSenha = new AlterarSenhaViewModel();
                return View(model);
            }

            var setEmail = await _userManager.SetEmailAsync(user, model.Email);
            var setUser = await _userManager.SetUserNameAsync(user, model.Email);
            if (!setEmail.Succeeded || !setUser.Succeeded)
            {
                foreach (var err in setEmail.Errors.Concat(setUser.Errors))
                    ModelState.AddModelError(string.Empty, err.Description);
                ViewBag.AlterarSenha = new AlterarSenhaViewModel();
                return View(model);
            }
        }

        user.NomeCompleto = model.NomeCompleto;
        user.Telefone = model.Telefone;
        var update = await _userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            foreach (var err in update.Errors) ModelState.AddModelError(string.Empty, err.Description);
            ViewBag.AlterarSenha = new AlterarSenhaViewModel();
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["msg"] = "Perfil atualizado.";
        return RedirectToAction(nameof(Perfil));
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AlterarSenha(AlterarSenhaViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var perfilVm = new EditarPerfilViewModel
        {
            NomeCompleto = user.NomeCompleto,
            Email = user.Email ?? string.Empty,
            Telefone = user.Telefone
        };

        if (!ModelState.IsValid)
        {
            ViewBag.AlterarSenha = model;
            return View(nameof(Perfil), perfilVm);
        }

        var result = await _userManager.ChangePasswordAsync(user, model.SenhaAtual, model.NovaSenha);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors) ModelState.AddModelError(string.Empty, err.Description);
            ViewBag.AlterarSenha = model;
            return View(nameof(Perfil), perfilVm);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["msg"] = "Senha alterada com sucesso.";
        return RedirectToAction(nameof(Perfil));
    }
}
