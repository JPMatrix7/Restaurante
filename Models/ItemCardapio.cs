using System.ComponentModel.DataAnnotations;

namespace Restaurante.Models;

public class ItemCardapio
{
    public int Id { get; set; }

    [Required(ErrorMessage = "O nome é obrigatório")]
    [StringLength(100)]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "A descrição é obrigatória")]
    [StringLength(500)]
    public string Descricao { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 9999.99, ErrorMessage = "Preço inválido")]
    [Display(Name = "Preço")]
    public decimal Preco { get; set; }

    [Required]
    [Display(Name = "Turno")]
    public Turno Turno { get; set; }

    [Required]
    [Display(Name = "Categoria")]
    public CategoriaPrato Categoria { get; set; } = CategoriaPrato.Bovina;

    [Display(Name = "Prato do dia (sugestão do chefe)")]
    public bool PratoDoDia { get; set; }

    [Display(Name = "Disponível")]
    public bool Ativo { get; set; } = true;

    public ICollection<Ingrediente> Ingredientes { get; set; } = new List<Ingrediente>();
}
