using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class Ingrediente
{
    public int Id { get; set; }

    [Required(ErrorMessage = "O nome é obrigatório")]
    [StringLength(80)]
    [Display(Name = "Nome")]
    public string Nome { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Descrição")]
    public string? Descricao { get; set; }

    [Display(Name = "Alérgeno")]
    public bool Alergeno { get; set; }

    public ICollection<ItemCardapio> Itens { get; set; } = new List<ItemCardapio>();
}
