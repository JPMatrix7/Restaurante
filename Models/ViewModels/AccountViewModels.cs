using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Informe o nome completo")]
    [Display(Name = "Nome completo")]
    [StringLength(150)]
    public string NomeCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail")]
    [EmailAddress(ErrorMessage = "E-mail inválido")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Telefone")]
    [RegularExpression(@"^\(\d{2}\)\d{4,5}-\d{4}$", ErrorMessage = "Formato esperado: (xx)xxxxx-xxxx")]
    public string? Telefone { get; set; }

    [Required(ErrorMessage = "Informe uma senha")]
    [DataType(DataType.Password)]
    [MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres")]
    [Display(Name = "Senha")]
    public string Senha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme a senha")]
    [DataType(DataType.Password)]
    [Compare(nameof(Senha), ErrorMessage = "As senhas não conferem")]
    [Display(Name = "Confirmar senha")]
    public string ConfirmarSenha { get; set; } = string.Empty;
}

public class EditarPerfilViewModel
{
    [Required(ErrorMessage = "Informe o nome completo")]
    [Display(Name = "Nome completo")]
    [StringLength(150)]
    public string NomeCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail")]
    [EmailAddress(ErrorMessage = "E-mail inválido")]
    [Display(Name = "E-mail de login")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Telefone")]
    [RegularExpression(@"^\(\d{2}\)\d{4,5}-\d{4}$", ErrorMessage = "Formato esperado: (xx)xxxxx-xxxx")]
    public string? Telefone { get; set; }
}

public class AlterarSenhaViewModel
{
    [Required(ErrorMessage = "Informe a senha atual")]
    [DataType(DataType.Password)]
    [Display(Name = "Senha atual")]
    public string SenhaAtual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a nova senha")]
    [DataType(DataType.Password)]
    [MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres")]
    [Display(Name = "Nova senha")]
    public string NovaSenha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme a nova senha")]
    [DataType(DataType.Password)]
    [Compare(nameof(NovaSenha), ErrorMessage = "As senhas não conferem")]
    [Display(Name = "Confirmar nova senha")]
    public string ConfirmarNovaSenha { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Informe o e-mail")]
    [EmailAddress]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha")]
    [DataType(DataType.Password)]
    [Display(Name = "Senha")]
    public string Senha { get; set; } = string.Empty;

    [Display(Name = "Mantenha-me conectado")]
    public bool Lembrar { get; set; }
}
