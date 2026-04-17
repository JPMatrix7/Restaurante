using Microsoft.AspNetCore.Identity;

namespace Restaurante.Models;

public class ApplicationUser : IdentityUser
{
    public string NomeCompleto { get; set; } = string.Empty;
    public string? Telefone { get; set; }

    public ICollection<EnderecoCliente> Enderecos { get; set; } = new List<EnderecoCliente>();

    public PerfilCliente? Perfil { get; set; }
}

public static class Roles
{
    public const string Gestor = "Gestor";
    public const string Cliente = "Cliente";
}
