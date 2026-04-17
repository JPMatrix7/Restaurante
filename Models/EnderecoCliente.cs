using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class EnderecoCliente
{
    public int Id { get; set; }

    public string ClienteId { get; set; } = string.Empty;
    public ApplicationUser? Cliente { get; set; }

    [Required(ErrorMessage = "Informe o endereço")]
    [StringLength(300)]
    [Display(Name = "Endereço completo")]
    public string Logradouro { get; set; } = string.Empty;

    [Display(Name = "Endereço principal")]
    public bool Principal { get; set; }
}
