using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class PerfilCliente
{
    public int Id { get; set; }

    public string UsuarioId { get; set; } = string.Empty;
    public ApplicationUser? Usuario { get; set; }

    [Display(Name = "Data de nascimento")]
    [DataType(DataType.Date)]
    public DateTime? DataNascimento { get; set; }

    [StringLength(14)]
    [Display(Name = "CPF")]
    [RegularExpression(@"^\d{3}\.\d{3}\.\d{3}-\d{2}$",
        ErrorMessage = "Formato esperado: 000.000.000-00")]
    public string? Cpf { get; set; }

    [StringLength(300)]
    [Display(Name = "Preferências alimentares")]
    public string? PreferenciasAlimentares { get; set; }

    [Display(Name = "Aceita receber promoções por e-mail")]
    public bool AceitaPromocoes { get; set; } = true;

    public DateTime CriadoEm { get; set; } = DateTime.Now;
}
