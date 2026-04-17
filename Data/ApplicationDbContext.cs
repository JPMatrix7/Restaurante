using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Restaurante.Models;

namespace Restaurante.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public override int SaveChanges()
    {
        PreencherDataReserva();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        PreencherDataReserva();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void PreencherDataReserva()
    {
        foreach (var entry in ChangeTracker.Entries<ReservaMesa>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.DataReserva = entry.Entity.DataHora.Date;
        }
    }

    public DbSet<ItemCardapio> ItensCardapio => Set<ItemCardapio>();
    public DbSet<Mesa> Mesas => Set<Mesa>();
    public DbSet<ReservaMesa> Reservas => Set<ReservaMesa>();
    public DbSet<TaxaDelivery> TaxasDelivery => Set<TaxaDelivery>();
    public DbSet<ConfiguracaoReserva> ConfiguracoesReserva => Set<ConfiguracaoReserva>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<ItemPedido> ItensPedido => Set<ItemPedido>();
    public DbSet<EnderecoCliente> EnderecoClientes => Set<EnderecoCliente>();
    public DbSet<AplicativoParceiro> AplicativosParceiros => Set<AplicativoParceiro>();
    public DbSet<Atendimento> Atendimentos => Set<Atendimento>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<SugestaoChefe> SugestoesChefe => Set<SugestaoChefe>();
    public DbSet<PerfilCliente> PerfisCliente => Set<PerfilCliente>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ItemCardapio>().Property(x => x.Preco).HasColumnType("decimal(10,2)");
        builder.Entity<TaxaDelivery>().Property(x => x.Valor).HasColumnType("decimal(10,2)");
        builder.Entity<Pedido>().Property(x => x.Subtotal).HasColumnType("decimal(10,2)");
        builder.Entity<Pedido>().Property(x => x.TaxaEntrega).HasColumnType("decimal(10,2)");
        builder.Entity<Pedido>().Property(x => x.Desconto).HasColumnType("decimal(10,2)");
        builder.Entity<Pedido>().Property(x => x.Total).HasColumnType("decimal(10,2)");
        builder.Entity<ItemPedido>().Property(x => x.PrecoUnitario).HasColumnType("decimal(10,2)");

        builder.Entity<Mesa>().HasIndex(m => m.Numero).IsUnique();

        builder.Entity<ReservaMesa>()
            .HasOne(r => r.Mesa)
            .WithMany(m => m.Reservas)
            .HasForeignKey(r => r.MesaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ReservaMesa>()
            .HasIndex(r => new { r.MesaId, r.DataReserva })
            .IsUnique()
            .HasFilter("[Status] IN (1, 2)");

        builder.Entity<EnderecoCliente>()
            .HasOne(e => e.Cliente)
            .WithMany(u => u.Enderecos)
            .HasForeignKey(e => e.ClienteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Atendimento>()
            .HasDiscriminator<string>("TipoAtendimento")
            .HasValue<AtendimentoPresencial>("Presencial")
            .HasValue<AtendimentoDeliveryProprio>("DeliveryProprio")
            .HasValue<AtendimentoDeliveryAplicativo>("DeliveryAplicativo");

        builder.Entity<Atendimento>()
            .HasOne(a => a.Pedido)
            .WithOne(p => p.Atendimento!)
            .HasForeignKey<Atendimento>(a => a.PedidoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AtendimentoDeliveryProprio>()
            .Property(x => x.TaxaFixa).HasColumnType("decimal(10,2)");
        builder.Entity<AtendimentoDeliveryAplicativo>()
            .Property(x => x.TaxaFixa).HasColumnType("decimal(10,2)");
        builder.Entity<AtendimentoDeliveryAplicativo>()
            .Property(x => x.ComissaoPercentual).HasColumnType("decimal(5,4)");

        builder.Entity<AplicativoParceiro>()
            .Property(x => x.Comissao).HasColumnType("decimal(5,4)");
        builder.Entity<AplicativoParceiro>()
            .Property(x => x.TaxaFixa).HasColumnType("decimal(10,2)");

        builder.Entity<AtendimentoDeliveryAplicativo>()
            .HasOne(a => a.AplicativoParceiro)
            .WithMany(p => p.Atendimentos)
            .HasForeignKey(a => a.AplicativoParceiroId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ItemCardapio>()
            .HasMany(i => i.Ingredientes)
            .WithMany(ing => ing.Itens)
            .UsingEntity(j => j.ToTable("ItemCardapioIngrediente"));

        builder.Entity<SugestaoChefe>()
            .HasIndex(s => new { s.Data, s.Turno })
            .IsUnique();

        builder.Entity<SugestaoChefe>()
            .HasOne(s => s.ItemCardapio)
            .WithMany()
            .HasForeignKey(s => s.ItemCardapioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PerfilCliente>()
            .HasIndex(p => p.UsuarioId).IsUnique();
        builder.Entity<PerfilCliente>()
            .HasOne(p => p.Usuario)
            .WithOne(u => u.Perfil!)
            .HasForeignKey<PerfilCliente>(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
